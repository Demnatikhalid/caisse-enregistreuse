using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IStoreSettingsRepository _settingsRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IPermissionService _permissionService;
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IClock _clock;

    public AuthService(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IStoreSettingsRepository settingsRepository,
        IAuditLogRepository auditLogRepository,
        IPasswordHasher passwordHasher,
        IPermissionService permissionService,
        ICurrentSessionContext sessionContext,
        IClock clock)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _settingsRepository = settingsRepository;
        _auditLogRepository = auditLogRepository;
        _passwordHasher = passwordHasher;
        _permissionService = permissionService;
        _sessionContext = sessionContext;
        _clock = clock;
    }

    public async Task<LoginResult> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var normalized = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized) || string.IsNullOrEmpty(password))
        {
            return new LoginResult(false, ErrorMessage: "Veuillez saisir votre nom d'utilisateur et votre mot de passe.");
        }

        var now = _clock.UtcNow;
        var settings = await _settingsRepository.GetOrCreateDefaultAsync(ct);
        var user = await _userRepository.GetByUsernameAsync(normalized, ct);

        if (user is null)
        {
            await RecordAuditAsync(null, normalized, "Auth.Login", $"User:{normalized}", AuditOutcome.Failure, "Utilisateur inconnu", ct);
            return new LoginResult(false, ErrorMessage: "Nom d'utilisateur ou mot de passe incorrect.");
        }

        if (!user.IsActive)
        {
            await RecordAuditAsync(user.Id, user.Username, "Auth.Login", $"User:{user.Username}", AuditOutcome.Denied, "Compte désactivé", ct);
            return new LoginResult(false, ErrorMessage: "Ce compte est désactivé. Contactez un administrateur.");
        }

        if (user.LockoutEndUtc is not null && user.LockoutEndUtc > now)
        {
            var remaining = user.LockoutEndUtc.Value - now;
            var minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
            await RecordAuditAsync(user.Id, user.Username, "Auth.Login", $"User:{user.Username}", AuditOutcome.Denied, "Compte temporairement verrouillé", ct);
            return new LoginResult(
                false,
                ErrorMessage: $"Compte temporairement verrouillé suite à plusieurs échecs. Réessayez dans {minutes} min.",
                IsLockedOut: true,
                LockoutEndUtc: user.LockoutEndUtc);
        }

        if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            user.UpdatedAtUtc = now;

            var maxAttempts = Math.Max(1, settings.MaxFailedLoginAttempts);
            if (user.FailedLoginAttempts >= maxAttempts)
            {
                user.LockoutEndUtc = now.AddMinutes(Math.Max(1, settings.LockoutMinutes));
                await _userRepository.UpdateAsync(user, ct);
                await RecordAuditAsync(
                    user.Id,
                    user.Username,
                    "Auth.AccountLocked",
                    $"User:{user.Username}",
                    AuditOutcome.Denied,
                    $"Verrouillage après {user.FailedLoginAttempts} tentatives échouées",
                    ct);

                return new LoginResult(
                    false,
                    ErrorMessage: $"Trop de tentatives échouées. Compte verrouillé pour {settings.LockoutMinutes} minutes.",
                    IsLockedOut: true,
                    LockoutEndUtc: user.LockoutEndUtc);
            }

            await _userRepository.UpdateAsync(user, ct);
            var remainingAttempts = maxAttempts - user.FailedLoginAttempts;
            await RecordAuditAsync(
                user.Id,
                user.Username,
                "Auth.Login",
                $"User:{user.Username}",
                AuditOutcome.Failure,
                $"Mot de passe invalide ({user.FailedLoginAttempts}/{maxAttempts})",
                ct);

            return new LoginResult(false, ErrorMessage: $"Identifiants invalides. Tentatives restantes avant verrouillage : {remainingAttempts}.");
        }

        // Succès de connexion : réinitialiser compteur & fermer éventuelles anciennes sessions ouvertes.
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        user.LastLoginUtc = now;
        user.UpdatedAtUtc = now;
        await _userRepository.UpdateAsync(user, ct);

        await _sessionRepository.CloseActiveSessionsForUserAsync(user.Id, SessionEndReason.Forced, now, ct);

        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            StartedAtUtc = now,
            LastActivityAtUtc = now,
            IsLocked = false,
            EndReason = SessionEndReason.Active,
            MachineName = Environment.MachineName
        };
        await _sessionRepository.AddAsync(session, ct);

        var permissions = await _permissionService.GetEffectivePermissionsAsync(user.Id, ct);
        _sessionContext.SetSession(user, session, permissions);

        await RecordAuditAsync(user.Id, user.Username, "Auth.Login", $"Session:{session.Id}", AuditOutcome.Success, $"Rôle: {user.Role}", ct);

        return new LoginResult(true, user, session);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.CurrentSession is null || _sessionContext.CurrentUser is null)
        {
            _sessionContext.Clear();
            return;
        }

        var now = _clock.UtcNow;
        var session = _sessionContext.CurrentSession;
        var user = _sessionContext.CurrentUser;

        session.EndedAtUtc = now;
        session.IsLocked = false;
        session.EndReason = SessionEndReason.Logout;
        await _sessionRepository.UpdateAsync(session, ct);

        await RecordAuditAsync(user.Id, user.Username, "Auth.Logout", $"Session:{session.Id}", AuditOutcome.Success, null, ct);
        _sessionContext.Clear();
    }

    public async Task LockSessionAsync(SessionEndReason reason = SessionEndReason.ManualLock, CancellationToken ct = default)
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.CurrentSession is null || _sessionContext.CurrentUser is null)
        {
            return;
        }

        if (_sessionContext.IsLocked)
        {
            return;
        }

        var session = _sessionContext.CurrentSession;
        var user = _sessionContext.CurrentUser;

        session.IsLocked = true;
        session.EndReason = reason;
        await _sessionRepository.UpdateAsync(session, ct);
        _sessionContext.SetLocked(true);

        await RecordAuditAsync(user.Id, user.Username, "Auth.SessionLocked", $"Session:{session.Id}", AuditOutcome.Success, reason.ToString(), ct);
    }

    public async Task<bool> UnlockSessionAsync(string password, CancellationToken ct = default)
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.CurrentSession is null || _sessionContext.CurrentUser is null)
        {
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        var user = await _userRepository.GetByIdWithPermissionsAsync(_sessionContext.CurrentUser.Id, ct);
        if (user is null || !user.IsActive)
        {
            return false;
        }

        var valid = _passwordHasher.VerifyPassword(password, user.PasswordHash);
        if (!valid)
        {
            await RecordAuditAsync(user.Id, user.Username, "Auth.SessionUnlock", $"Session:{_sessionContext.CurrentSession.Id}", AuditOutcome.Failure, "Mot de passe de déverrouillage incorrect", ct);
            return false;
        }

        var now = _clock.UtcNow;
        var session = _sessionContext.CurrentSession;
        session.IsLocked = false;
        session.EndReason = SessionEndReason.Active;
        session.LastActivityAtUtc = now;
        await _sessionRepository.UpdateAsync(session, ct);

        var refreshedPermissions = await _permissionService.GetEffectivePermissionsAsync(user.Id, ct);
        _sessionContext.SetSession(user, session, refreshedPermissions);

        await RecordAuditAsync(user.Id, user.Username, "Auth.SessionUnlock", $"Session:{session.Id}", AuditOutcome.Success, null, ct);
        return true;
    }

    public async Task TouchActivityAsync(CancellationToken ct = default)
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.IsLocked || _sessionContext.CurrentSession is null)
        {
            return;
        }

        var session = _sessionContext.CurrentSession;
        var now = _clock.UtcNow;

        // Évite des écritures SQLite excessives à chaque mouvement de souris (persiste au plus toutes les 30s).
        if ((now - session.LastActivityAtUtc) < TimeSpan.FromSeconds(30))
        {
            return;
        }

        session.LastActivityAtUtc = now;
        await _sessionRepository.UpdateAsync(session, ct);
    }

    public async Task<bool> CheckAndEnforceInactivityTimeoutAsync(CancellationToken ct = default)
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.IsLocked || _sessionContext.CurrentSession is null)
        {
            return false;
        }

        var settings = await _settingsRepository.GetOrCreateDefaultAsync(ct);
        if (settings.InactivityTimeoutMinutes <= 0)
        {
            return false;
        }

        var elapsed = _clock.UtcNow - _sessionContext.CurrentSession.LastActivityAtUtc;
        if (elapsed >= TimeSpan.FromMinutes(settings.InactivityTimeoutMinutes))
        {
            await LockSessionAsync(SessionEndReason.InactivityTimeout, ct);
            return true;
        }

        return false;
    }

    private Task RecordAuditAsync(
        Guid? userId,
        string? username,
        string action,
        string target,
        AuditOutcome outcome,
        string? details,
        CancellationToken ct)
    {
        return _auditLogRepository.AddAsync(new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = _clock.UtcNow,
            UserId = userId,
            Username = username,
            Action = action,
            TargetObject = target,
            Outcome = outcome,
            Details = details
        }, ct);
    }
}
