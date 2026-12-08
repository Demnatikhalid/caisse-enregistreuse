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

    public async Task InitializeAsync(bool seedDefaultUsers = true, bool seedSampleCatalog = true, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);
        var now = _clock.UtcNow;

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
                UpdatedAtUtc = now
            }, ct);
        }

        if (seedDefaultUsers && !await db.Users.AnyAsync(ct))
        {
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

        if (seedSampleCatalog && !await db.Categories.AnyAsync(ct))
        {
            var catBoissons = new Category { Id = Guid.NewGuid(), Name = "Boissons", DisplayOrder = 1, ColorHex = "#16B8AD", CreatedAtUtc = now };
            var catEpicerie = new Category { Id = Guid.NewGuid(), Name = "Épicerie", DisplayOrder = 2, ColorHex = "#2463C5", CreatedAtUtc = now };
            var catAlimentaire = new Category { Id = Guid.NewGuid(), Name = "Alimentaire", DisplayOrder = 3, ColorHex = "#178453", CreatedAtUtc = now };
            var catHygiene = new Category { Id = Guid.NewGuid(), Name = "Hygiène", DisplayOrder = 4, ColorHex = "#142D50", CreatedAtUtc = now };
            var catInfo = new Category { Id = Guid.NewGuid(), Name = "Informatique", DisplayOrder = 5, ColorHex = "#F0A43A", CreatedAtUtc = now };
            var catAccessoires = new Category { Id = Guid.NewGuid(), Name = "Accessoires", DisplayOrder = 6, ColorHex = "#2463C5", CreatedAtUtc = now };
            var catAutres = new Category { Id = Guid.NewGuid(), Name = "Autres", DisplayOrder = 7, ColorHex = "#64748B", CreatedAtUtc = now };

            await db.Categories.AddRangeAsync([catBoissons, catEpicerie, catAlimentaire, catHygiene, catInfo, catAccessoires, catAutres], ct);

            var sampleProducts = new[]
            {
                MakeSeedProduct("6111035000101", "BOI-001", "Eau Minérale Sidi Ali 1.5L", catBoissons.Id, 4.20m, 6.00m, 48m, "Bouteille", now),
                MakeSeedProduct("6111035000102", "BOI-002", "Jus Valencia Orange 1L", catBoissons.Id, 11.50m, 15.00m, 24m, "Brique", now),
                MakeSeedProduct("6111035000103", "BOI-003", "Coca-Cola Canette 33cl", catBoissons.Id, 4.00m, 5.50m, 60m, "Canette", now),
                MakeSeedProduct("6111035000201", "EPI-001", "Thé Vert Sultan 200g", catEpicerie.Id, 14.00m, 18.50m, 30m, "Boîte", now),
                MakeSeedProduct("6111035000202", "EPI-002", "Sucre En Morceaux Cosumar 1Kg", catEpicerie.Id, 7.20m, 9.00m, 40m, "Paquet", now),
                MakeSeedProduct("6111035000203", "EPI-003", "Huile de Table Lesieur 1L", catEpicerie.Id, 18.00m, 22.50m, 25m, "Bouteille", now),
                MakeSeedProduct("6111035000301", "ALI-001", "Lait UHT Centrale 1L", catAlimentaire.Id, 8.20m, 10.00m, 36m, "Brique", now),
                MakeSeedProduct("6111035000302", "ALI-002", "Café Moulu Samar 250g", catAlimentaire.Id, 21.00m, 27.00m, 18m, "Paquet", now),
                MakeSeedProduct("6111035000303", "ALI-003", "Biscuit Merendina", catAlimentaire.Id, 1.50m, 2.00m, 80m, "Unité", now),
                MakeSeedProduct("6111035000401", "HYG-001", "Savon Crème Dove 100g", catHygiene.Id, 9.00m, 12.50m, 22m, "Unité", now),
                MakeSeedProduct("6111035000501", "INF-001", "Câble USB-C Rapide 1m", catAccessoires.Id, 18.00m, 35.00m, 15m, "Unité", now),
                MakeSeedProduct("6111035000502", "INF-002", "Souris Sans Fil Optique", catInfo.Id, 45.00m, 79.00m, 10m, "Unité", now)
            };

            await db.Products.AddRangeAsync(sampleProducts, ct);
        }

        await db.SaveChangesAsync(ct);
    }

    private static Product MakeSeedProduct(
        string barcode,
        string reference,
        string name,
        Guid categoryId,
        decimal purchasePrice,
        decimal salePrice,
        decimal stock,
        string unit,
        DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            Barcode = barcode,
            Reference = reference,
            Name = name,
            CategoryId = categoryId,
            PurchasePrice = purchasePrice,
            SalePrice = salePrice,
            StockQuantity = stock,
            MinStockAlert = 5m,
            Unit = unit,
            VatRate = 20.00m,
            TrackStock = true,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
}
