using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public UserRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Include(u => u.Permissions)
            .FirstOrDefaultAsync(u => u.Username == normalizedUsername, ct);
    }

    public async Task<User?> GetByIdWithPermissionsAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Include(u => u.Permissions)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .OrderBy(u => u.Role)
            .ThenBy(u => u.FullName)
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Users.AnyAsync(u => u.Username == normalizedUsername, ct);
    }

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.Users.AddAsync(user, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Attach(user);
        db.Entry(user).State = EntityState.Modified;
        await db.SaveChangesAsync(ct);
    }

    public async Task UpsertPermissionAsync(UserPermission permission, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var existing = await db.UserPermissions
            .FirstOrDefaultAsync(p => p.UserId == permission.UserId && p.Permission == permission.Permission, ct);

        if (existing is null)
        {
            await db.UserPermissions.AddAsync(permission, ct);
        }
        else
        {
            existing.IsGranted = permission.IsGranted;
            existing.GrantedAtUtc = permission.GrantedAtUtc;
            existing.GrantedByUserId = permission.GrantedByUserId;
        }

        await db.SaveChangesAsync(ct);
    }
}

public sealed class UserSessionRepository : IUserSessionRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public UserSessionRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task AddAsync(UserSession session, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.UserSessions.AddAsync(session, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserSession?> GetByIdAsync(Guid sessionId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.UserSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId, ct);
    }

    public async Task UpdateAsync(UserSession session, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Attach(session);
        db.Entry(session).State = EntityState.Modified;
        await db.SaveChangesAsync(ct);
    }

    public async Task CloseActiveSessionsForUserAsync(Guid userId, SessionEndReason reason, DateTime endedAtUtc, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var active = await db.UserSessions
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

        await db.SaveChangesAsync(ct);
    }
}

public sealed class StoreSettingsRepository : IStoreSettingsRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public StoreSettingsRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<StoreSettings> GetOrCreateDefaultAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var existing = await db.StoreSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (existing is not null)
        {
            return existing;
        }

        var created = new StoreSettings();
        await db.StoreSettings.AddAsync(created, ct);
        await db.SaveChangesAsync(ct);
        return created;
    }

    public async Task UpdateAsync(StoreSettings settings, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Attach(settings);
        db.Entry(settings).State = EntityState.Modified;
        await db.SaveChangesAsync(ct);
    }
}

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public AuditLogRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task AddAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.AuditLogs.AddAsync(entry, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetRecentAsync(int maxCount = 100, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(maxCount)
            .ToListAsync(ct);
    }
}
