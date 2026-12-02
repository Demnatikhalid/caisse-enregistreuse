using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Application.Services;

public sealed class UserManagementService : IUserManagementService
{
    private readonly IUserRepository _userRepository;
    private readonly IPermissionService _permissionService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditService _auditService;
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IClock _clock;

    public UserManagementService(
        IUserRepository userRepository,
        IPermissionService permissionService,
        IPasswordHasher passwordHasher,
        IAuditService auditService,
        ICurrentSessionContext sessionContext,
        IClock clock)
    {
        _userRepository = userRepository;
        _permissionService = permissionService;
        _passwordHasher = passwordHasher;
        _auditService = auditService;
        _sessionContext = sessionContext;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.EmployeesManage, "User.List", "Users", ct);
        var users = await _userRepository.GetAllAsync(ct);
        return users.Select(MapSummary).ToList();
    }

    public async Task<UserSummaryDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.EmployeesManage, "User.Create", $"User:{request.Username}", ct);

        var fullName = (request.FullName ?? string.Empty).Trim();
        var username = (request.Username ?? string.Empty).Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("Le nom complet est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
        {
            throw new DomainException("Le nom d'utilisateur doit contenir au moins 3 caractères.");
        }

        if (string.IsNullOrWhiteSpace(request.PlainPassword) || request.PlainPassword.Length < 6)
        {
            throw new DomainException("Le mot de passe doit contenir au moins 6 caractères.");
        }

        if (await _userRepository.ExistsByUsernameAsync(username, ct))
        {
            throw new DomainException($"Le nom d'utilisateur '{username}' existe déjà.");
        }

        var now = _clock.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Username = username,
            PasswordHash = _passwordHasher.HashPassword(request.PlainPassword),
            Role = request.Role,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        await _userRepository.AddAsync(user, ct);
        await _auditService.LogAsync("User.Create", $"User:{user.Username}", AuditOutcome.Success, newValue: $"Rôle={user.Role}", ct: ct);

        return MapSummary(user);
    }

    public async Task SetUserActiveAsync(Guid targetUserId, bool isActive, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.EmployeesManage, "User.SetActive", $"User:{targetUserId}", ct);

        var user = await _userRepository.GetByIdWithPermissionsAsync(targetUserId, ct)
                   ?? throw new DomainException("Utilisateur introuvable.");

        if (!isActive && _sessionContext.CurrentUser?.Id == user.Id)
        {
            throw new DomainException("Vous ne pouvez pas désactiver votre propre compte actif.");
        }

        var previous = user.IsActive ? "Actif" : "Inactif";
        user.IsActive = isActive;
        user.UpdatedAtUtc = _clock.UtcNow;
        await _userRepository.UpdateAsync(user, ct);

        await _auditService.LogAsync(
            "User.SetActive",
            $"User:{user.Username}",
            AuditOutcome.Success,
            oldValue: previous,
            newValue: isActive ? "Actif" : "Inactif",
            ct: ct);
    }

    public async Task ResetPasswordAsync(Guid targetUserId, string newPlainPassword, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.EmployeesManage, "User.ResetPassword", $"User:{targetUserId}", ct);

        if (string.IsNullOrWhiteSpace(newPlainPassword) || newPlainPassword.Length < 6)
        {
            throw new DomainException("Le nouveau mot de passe doit contenir au moins 6 caractères.");
        }

        var user = await _userRepository.GetByIdWithPermissionsAsync(targetUserId, ct)
                   ?? throw new DomainException("Utilisateur introuvable.");

        user.PasswordHash = _passwordHasher.HashPassword(newPlainPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        user.UpdatedAtUtc = _clock.UtcNow;
        await _userRepository.UpdateAsync(user, ct);

        await _auditService.LogAsync("User.ResetPassword", $"User:{user.Username}", AuditOutcome.Success, details: "Réinitialisation mot de passe et déverrouillage", ct: ct);
    }

    private static UserSummaryDto MapSummary(User u) =>
        new(u.Id, u.FullName, u.Username, u.Role, u.IsActive, u.LastLoginUtc, u.FailedLoginAttempts, u.LockoutEndUtc);
}
