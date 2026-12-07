using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Infrastructure.Persistence;

/// <summary>
/// Applique les migrations SQLite et initialise les données par défaut si la base est vierge.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;

    public DatabaseInitializer(
        IDbContextFactory<MercaPosDbContext> dbFactory,
        IPasswordHasher passwordHasher,
        IClock clock)
    {
        _dbFactory = dbFactory;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    public async Task InitializeAsync(bool seedDefaultUsers = true, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);

        if (!await db.StoreSettings.AnyAsync(ct))
        {
            await db.StoreSettings.AddAsync(new StoreSettings
            {
                Id = Guid.NewGuid(),
                StoreName = "MercaPOS Store",
                Slogan = "Votre commerce, notre priorité.",
                Country = "Maroc",
                CurrencyCode = "MAD",
                CurrencySymbol = "DH",
                Language = "fr-MA",
                DateFormat = "dd/MM/yyyy",
                IsVatEnabled = false,
                DefaultVatRate = 20.00m,
                Sector = BusinessSector.GeneralRetail,
                InactivityTimeoutMinutes = 15,
                MaxFailedLoginAttempts = 5,
                LockoutMinutes = 10,
                UpdatedAtUtc = _clock.UtcNow
            }, ct);
        }

        if (seedDefaultUsers && !await db.Users.AnyAsync(ct))
        {
            var now = _clock.UtcNow;
            var initialUsers = new[]
            {
                new User
                {
                    Id = Guid.NewGuid(),
                    FullName = "Administrateur Principal",
                    Username = "admin",
                    PasswordHash = _passwordHasher.HashPassword("Admin@2026!"),
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new User
                {
                    Id = Guid.NewGuid(),
                    FullName = "Caissier Principal",
                    Username = "caissier",
                    PasswordHash = _passwordHasher.HashPassword("Caissier@2026!"),
                    Role = UserRole.User,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new User
                {
                    Id = Guid.NewGuid(),
                    FullName = "Technicien Installation",
                    Username = "technicien",
                    PasswordHash = _passwordHasher.HashPassword("Tech@2026!"),
                    Role = UserRole.Technician,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                }
            };

            await db.Users.AddRangeAsync(initialUsers, ct);
            await db.AuditLogs.AddAsync(new AuditLogEntry
            {
                Id = Guid.NewGuid(),
                OccurredAtUtc = now,
                Action = "System.Initialize",
                TargetObject = "Database",
                Outcome = AuditOutcome.Success,
                Details = "Initialisation de la base SQLite et des comptes par défaut."
            }, ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
