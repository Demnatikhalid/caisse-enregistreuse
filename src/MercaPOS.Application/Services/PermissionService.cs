using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Domain.Security;

namespace MercaPOS.Application.Services;

public sealed class PermissionService : IPermissionService
{
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IClock _clock;

    public PermissionService(
        ICurrentSessionContext sessionContext,
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository,
        IClock clock)
    {
        _sessionContext = sessionContext;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
        _clock = clock;
    }

    public bool HasPermission(PermissionCode permission)
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.IsLocked)
        {
            return false;
        }

        return _sessionContext.EffectivePermissions.Contains(permission);
    }

    public async Task EnsurePermissionAsync(
        PermissionCode permission,
        string actionName,
        string targetObject,
        CancellationToken ct = default)
    {
        if (HasPermission(permission))
        {
            return;
        }

        var reason = !_sessionContext.IsAuthenticated
            ? "Session non authentifiée"
            : _sessionContext.IsLocked
                ? "Session verrouillée"
                : $"Permission manquante : {permission}";

        await _auditLogRepository.AddAsync(new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = _clock.UtcNow,
            UserId = _sessionContext.CurrentUser?.Id,
            Username = _sessionContext.CurrentUser?.Username,
            Action = actionName,
            TargetObject = targetObject,
            Outcome = AuditOutcome.Denied,
            Details = reason
        }, ct);

        throw new UnauthorizedOperationException(permission, $"Opération refusée ({reason}).");
    }

    public async Task<IReadOnlySet<PermissionCode>> GetEffectivePermissionsAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdWithPermissionsAsync(userId, ct)
                   ?? throw new DomainException("Utilisateur introuvable.");

        var effective = new HashSet<PermissionCode>(RolePermissionDefaults.GetDefaultsForRole(user.Role));

        foreach (var ov in user.Permissions)
        {
            if (ov.IsGranted)
            {
                effective.Add(ov.Permission);
            }
            else
            {
                effective.Remove(ov.Permission);
            }
        }

        return effective;
    }

    public async Task<IReadOnlyList<UserPermission>> GetUserPermissionOverridesAsync(Guid userId, CancellationToken ct = default)
    {
        await EnsurePermissionAsync(PermissionCode.PermissionsManage, "Permission.Read", $"User:{userId}", ct);
        var user = await _userRepository.GetByIdWithPermissionsAsync(userId, ct)
                   ?? throw new DomainException("Utilisateur introuvable.");
        return user.Permissions.OrderBy(p => p.Permission).ToList();
    }

    public async Task SetUserPermissionOverrideAsync(
        Guid targetUserId,
        PermissionCode permission,
        bool isGranted,
        CancellationToken ct = default)
    {
        await EnsurePermissionAsync(PermissionCode.PermissionsManage, "Permission.Update", $"User:{targetUserId}", ct);

        var targetUser = await _userRepository.GetByIdWithPermissionsAsync(targetUserId, ct)
                         ?? throw new DomainException("Utilisateur cible introuvable.");

        if (_sessionContext.CurrentUser?.Role != UserRole.Admin)
        {
            throw new UnauthorizedOperationException(PermissionCode.PermissionsManage, "Seul un administrateur peut modifier les permissions.");
        }

        // Un administrateur ne peut pas s'octroyer ou octroyer des droits réservés exclusivement au technicien d'installation/licence serveur.
        if (isGranted && permission is PermissionCode.SystemInstall or PermissionCode.LicenseActivate)
        {
            throw new UnauthorizedOperationException(permission, "Cette permission technique réservée ne peut pas être attribuée depuis l'administration.");
        }

        var previous = targetUser.Permissions.FirstOrDefault(p => p.Permission == permission)?.IsGranted.ToString() ?? "Défaut rôle";

        await _userRepository.UpsertPermissionAsync(new UserPermission
        {
            Id = Guid.NewGuid(),
            UserId = targetUserId,
            Permission = permission,
            IsGranted = isGranted,
            GrantedAtUtc = _clock.UtcNow,
            GrantedByUserId = _sessionContext.CurrentUser?.Id
        }, ct);

        await _auditLogRepository.AddAsync(new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = _clock.UtcNow,
            UserId = _sessionContext.CurrentUser?.Id,
            Username = _sessionContext.CurrentUser?.Username,
            Action = "Permission.Update",
            TargetObject = $"User:{targetUser.Username}/{permission}",
            OldValue = previous,
            NewValue = isGranted ? "Accordée" : "Révoquée",
            Outcome = AuditOutcome.Success
        }, ct);

        if (_sessionContext.CurrentUser?.Id == targetUserId)
        {
            var refreshed = await GetEffectivePermissionsAsync(targetUserId, ct);
            _sessionContext.UpdatePermissions(refreshed);
        }
    }
}
