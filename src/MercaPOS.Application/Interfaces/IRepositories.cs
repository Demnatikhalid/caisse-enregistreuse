using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken ct = default);
    Task<User?> GetByIdWithPermissionsAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);
    Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
    Task UpsertPermissionAsync(UserPermission permission, CancellationToken ct = default);
}

public interface IUserSessionRepository
{
    Task AddAsync(UserSession session, CancellationToken ct = default);
    Task<UserSession?> GetByIdAsync(Guid sessionId, CancellationToken ct = default);
    Task UpdateAsync(UserSession session, CancellationToken ct = default);
    Task CloseActiveSessionsForUserAsync(Guid userId, SessionEndReason reason, DateTime endedAtUtc, CancellationToken ct = default);
}

public interface IStoreSettingsRepository
{
    Task<StoreSettings> GetOrCreateDefaultAsync(CancellationToken ct = default);
    Task UpdateAsync(StoreSettings settings, CancellationToken ct = default);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLogEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLogEntry>> GetRecentAsync(int maxCount = 100, CancellationToken ct = default);
}
