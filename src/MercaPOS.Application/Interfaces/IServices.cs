using MercaPOS.Application.DTOs;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResult> LoginAsync(string username, string password, CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);
    Task LockSessionAsync(SessionEndReason reason = SessionEndReason.ManualLock, CancellationToken ct = default);
    Task<bool> UnlockSessionAsync(string password, CancellationToken ct = default);
    Task TouchActivityAsync(CancellationToken ct = default);
    Task<bool> CheckAndEnforceInactivityTimeoutAsync(CancellationToken ct = default);
}

public interface IPermissionService
{
    bool HasPermission(PermissionCode permission);
    Task EnsurePermissionAsync(PermissionCode permission, string actionName, string targetObject, CancellationToken ct = default);
    Task<IReadOnlySet<PermissionCode>> GetEffectivePermissionsAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserPermission>> GetUserPermissionOverridesAsync(Guid userId, CancellationToken ct = default);
    Task SetUserPermissionOverrideAsync(Guid targetUserId, PermissionCode permission, bool isGranted, CancellationToken ct = default);
}

public interface IAuditService
{
    Task LogAsync(
        string action,
        string targetObject,
        AuditOutcome outcome = AuditOutcome.Success,
        string? oldValue = null,
        string? newValue = null,
        string? details = null,
        Guid? explicitUserId = null,
        string? explicitUsername = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<AuditLogEntry>> GetRecentLogsAsync(int maxCount = 100, CancellationToken ct = default);
}

public interface IUserManagementService
{
    Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(CancellationToken ct = default);
    Task<UserSummaryDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task SetUserActiveAsync(Guid targetUserId, bool isActive, CancellationToken ct = default);
    Task ResetPasswordAsync(Guid targetUserId, string newPlainPassword, CancellationToken ct = default);
}

public interface IStoreSettingsService
{
    Task<StoreSettings> GetSettingsAsync(CancellationToken ct = default);
    Task UpdateSettingsAsync(StoreSettings updated, CancellationToken ct = default);
}

public interface INavigationCatalogService
{
    IReadOnlyList<NavigationModuleDescriptor> GetModulesForCurrentUser();
}
