using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly MercaPosDbContext _db;

    public UserRepository(MercaPosDbContext db) => _db = db;

    public Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken ct = default) =>
        _db.Users.Include(u => u.Permissions).FirstOrDefaultAsync(u => u.Username == normalizedUsername, ct);

    public Task<User?> GetByIdWithPermissionsAsync(Guid userId, CancellationToken ct = default) =>
        _db.Users.Include(u => u.Permissions).FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Users.AsNoTracking().OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync(ct);

    public Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken ct = default) =>
        _db.Users.AnyAsync(u => u.Username == normalizedUsername, ct);

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await _db.Users.AddAsync(user, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpsertPermissionAsync(UserPermission permission, CancellationToken ct = default)
    {
        var existing = await _db.UserPermissions
            .FirstOrDefaultAsync(p => p.UserId == permission.UserId && p.Permission == permission.Permission, ct);

        if (existing is null)
        {
            await _db.UserPermissions.AddAsync(permission, ct);
        }
        else
        {
            existing.IsGranted = permission.IsGranted;
            existing.GrantedAtUtc = permission.GrantedAtUtc;
            existing.GrantedByUserId = permission.GrantedByUserId;
        }

        await _db.SaveChangesAsync(ct);
    }
}

public sealed class UserSessionRepository : IUserSessionRepository
{
    private readonly MercaPosDbContext _db;

    public UserSessionRepository(MercaPosDbContext db) => _db = db;

    public async Task AddAsync(UserSession session, CancellationToken ct = default)
    {
        await _db.UserSessions.AddAsync(session, ct);
        await _db.SaveChangesAsync(ct);
    }

    public Task<UserSession?> GetByIdAsync(Guid sessionId, CancellationToken ct = default) =>
        _db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);

    public async Task UpdateAsync(UserSession session, CancellationToken ct = default)
    {
        _db.UserSessions.Update(session);
        await _db.SaveChangesAsync(ct);
    }

    public async Task CloseActiveSessionsForUserAsync(Guid userId, SessionEndReason reason, DateTime endedAtUtc, CancellationToken ct = default)
    {
        var active = await _db.UserSessions
            .Where(s => s.UserId == userId && s.EndedAtUtc == null)
            .ToListAsync(ct);

        if (active.Count == 0)
        {
            return;
        }

        foreach (var session in active)
        {
            session.EndedAtUtc = endedAtUtc;
            session.IsLocked = false;
            session.EndReason = reason;
        }

        await _db.SaveChangesAsync(ct);
    }
}

public sealed class StoreSettingsRepository : IStoreSettingsRepository
{
    private readonly MercaPosDbContext _db;

    public StoreSettingsRepository(MercaPosDbContext db) => _db = db;

    public async Task<StoreSettings> GetOrCreateDefaultAsync(CancellationToken ct = default)
    {
        var existing = await _db.StoreSettings.FirstOrDefaultAsync(ct);
        if (existing is not null)
        {
            return existing;
        }

        var created = new StoreSettings();
        await _db.StoreSettings.AddAsync(created, ct);
        await _db.SaveChangesAsync(ct);
        return created;
    }

    public async Task UpdateAsync(StoreSettings settings, CancellationToken ct = default)
    {
        _db.StoreSettings.Update(settings);
        await _db.SaveChangesAsync(ct);
    }
}

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly MercaPosDbContext _db;

    public AuditLogRepository(MercaPosDbContext db) => _db = db;

    public async Task AddAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await _db.AuditLogs.AddAsync(entry, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetRecentAsync(int maxCount = 100, CancellationToken ct = default) =>
        await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(maxCount)
            .ToListAsync(ct);
}
