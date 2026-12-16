using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Infrastructure.Persistence;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public CategoryRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<Category>> GetAllAsync(bool activeOnly = true, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Categories.AsNoTracking();
        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }
        return await query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToListAsync(ct);
    }

    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task AddAsync(Category category, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.Categories.AddAsync(category, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Category category, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Attach(category);
        db.Entry(category).State = EntityState.Modified;
        await db.SaveChangesAsync(ct);
    }
}

public sealed class ProductRepository : IProductRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public ProductRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<Product>> SearchAsync(
        string? query,
        Guid? categoryId = null,
        bool activeOnly = true,
        int maxResults = 120,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var q = db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (activeOnly)
        {
            q = q.Where(p => p.IsActive);
        }

        if (categoryId is Guid catId)
        {
            q = q.Where(p => p.CategoryId == catId);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLowerInvariant();
            q = q.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Reference.ToLower().Contains(term) ||
                (p.Barcode != null && p.Barcode.ToLower().Contains(term)));
        }

        return await q
            .OrderBy(p => p.Category != null ? p.Category.DisplayOrder : int.MaxValue)
            .ThenBy(p => p.Category != null ? p.Category.Name : string.Empty)
            .ThenBy(p => p.Name)
            .Take(Math.Clamp(maxResults, 1, 500))
            .ToListAsync(ct);
    }

    public async Task<Product?> FindByBarcodeOrReferenceAsync(string code, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var normalized = code.Trim().ToLowerInvariant();
        return await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p =>
                p.IsActive &&
                ((p.Barcode != null && p.Barcode.ToLower() == normalized) ||
                 p.Reference.ToLower() == normalized), ct);
    }

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<bool> ExistsBarcodeAsync(string barcode, Guid? excludeProductId = null, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var norm = barcode.Trim().ToLowerInvariant();
        return await db.Products.AnyAsync(
            p => p.Barcode != null && p.Barcode.ToLower() == norm && (excludeProductId == null || p.Id != excludeProductId),
            ct);
    }

    public async Task<bool> ExistsReferenceAsync(string reference, Guid? excludeProductId = null, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var norm = reference.Trim().ToLowerInvariant();
        return await db.Products.AnyAsync(
            p => p.Reference.ToLower() == norm && (excludeProductId == null || p.Id != excludeProductId),
            ct);
    }

    public async Task AddAsync(Product product, StockMovement? initialMovement, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.Products.AddAsync(product, ct);
        if (initialMovement is not null)
        {
            await db.StockMovements.AddAsync(initialMovement, ct);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Attach(product);
        db.Entry(product).State = EntityState.Modified;
        await db.SaveChangesAsync(ct);
    }
}

public sealed class HeldCartRepository : IHeldCartRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public HeldCartRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<IReadOnlyList<HeldCart>> GetAllAsync(Guid? cashierUserId = null, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.HeldCarts.AsNoTracking();
        if (cashierUserId is Guid uid)
        {
            query = query.Where(h => h.CashierUserId == uid);
        }

        return await query.OrderByDescending(h => h.CreatedAtUtc).ToListAsync(ct);
    }

    public async Task<HeldCart?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.HeldCarts.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id, ct);
    }

    public async Task AddAsync(HeldCart cart, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.HeldCarts.AddAsync(cart, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var existing = await db.HeldCarts.FirstOrDefaultAsync(h => h.Id == id, ct);
        if (existing is not null)
        {
            db.HeldCarts.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }
}

public sealed class SaleRepository : ISaleRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public SaleRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<string> GenerateNextTicketNumberAsync(DateTime utcNow, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var datePrefix = $"T-{utcNow.ToLocalTime():yyyyMMdd}-";
        var todayCount = await db.Sales.CountAsync(s => s.TicketNumber.StartsWith(datePrefix), ct);
        return $"{datePrefix}{todayCount + 1:0000}";
    }

    public async Task<CompleteSaleTransactionOutcome> CompleteSaleAtomicAsync(
        Sale sale,
        IReadOnlyList<(Guid ProductId, decimal QuantityToDeduct)> stockDeductions,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var warnings = new List<string>();

        // Agrège par ProductId si un même produit apparaît sur plusieurs lignes.
        var groupedDeductions = stockDeductions
            .GroupBy(x => x.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: PosPriceCalculator.RoundQuantity(g.Sum(i => i.QuantityToDeduct))))
            .ToList();

        foreach (var (productId, qtyToDeduct) in groupedDeductions)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct)
                          ?? throw new DomainException("Produit introuvable lors de la mise à jour du stock.");

            if (!product.TrackStock)
            {
                continue;
            }

            if (product.StockQuantity < qtyToDeduct)
            {
                throw new DomainException(
                    $"Stock insuffisant pour '{product.Name}' (disponible : {product.StockQuantity:0.###} {product.Unit}, demandé : {qtyToDeduct:0.###}).");
            }

            var before = product.StockQuantity;
            var after = PosPriceCalculator.RoundQuantity(before - qtyToDeduct);
            product.StockQuantity = after;
            product.UpdatedAtUtc = sale.OccurredAtUtc;

            await db.StockMovements.AddAsync(new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                MovementType = StockMovementType.Sale,
                QuantityDelta = -qtyToDeduct,
                QuantityBefore = before,
                QuantityAfter = after,
                Reason = $"Vente {sale.TicketNumber}",
                ReferenceId = sale.Id,
                UserId = sale.CashierUserId,
                Username = sale.CashierName,
                OccurredAtUtc = sale.OccurredAtUtc
            }, ct);

            if (after <= product.MinStockAlert)
            {
                warnings.Add($"Stock faible : {product.Name} ({after:0.###} {product.Unit} restant(s))");
            }
        }

        await db.Sales.AddAsync(sale, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new CompleteSaleTransactionOutcome(sale, warnings);
    }

    public async Task<IReadOnlyList<Sale>> GetHistoryAsync(
        Guid? filterCashierUserId,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        string? ticketQuery = null,
        int maxResults = 150,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var q = db.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .AsQueryable();

        if (filterCashierUserId is Guid cashierId)
        {
            q = q.Where(s => s.CashierUserId == cashierId);
        }

        if (fromUtc is DateTime from)
        {
            q = q.Where(s => s.OccurredAtUtc >= from);
        }

        if (toUtc is DateTime to)
        {
            q = q.Where(s => s.OccurredAtUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(ticketQuery))
        {
            var term = ticketQuery.Trim().ToLowerInvariant();
            q = q.Where(s => s.TicketNumber.ToLower().Contains(term) || s.CashierName.ToLower().Contains(term));
        }

        return await q
            .OrderByDescending(s => s.OccurredAtUtc)
            .Take(Math.Clamp(maxResults, 1, 500))
            .ToListAsync(ct);
    }

    public async Task<Sale?> GetByIdWithDetailsAsync(Guid saleId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
    }

    public async Task UpdateStatusWithStockRestoreAtomicAsync(
        Guid saleId,
        SaleStatus newStatus,
        StockMovementType movementType,
        string reason,
        Guid? actorUserId,
        string? actorUsername,
        DateTime occurredAtUtc,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var sale = await db.Sales
            .Include(s => s.Lines)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct)
            ?? throw new DomainException("Ticket introuvable.");

        if (sale.Status != SaleStatus.Completed)
        {
            throw new DomainException($"Ce ticket ({sale.TicketNumber}) a déjà le statut '{sale.Status}'.");
        }

        foreach (var line in sale.Lines.Where(l => l.ProductId is not null))
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == line.ProductId!.Value, ct);
            if (product is null || !product.TrackStock)
            {
                continue;
            }

            var before = product.StockQuantity;
            var after = PosPriceCalculator.RoundQuantity(before + line.Quantity);
            product.StockQuantity = after;
            product.UpdatedAtUtc = occurredAtUtc;

            await db.StockMovements.AddAsync(new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                MovementType = movementType,
                QuantityDelta = line.Quantity,
                QuantityBefore = before,
                QuantityAfter = after,
                Reason = $"{reason} ({sale.TicketNumber})",
                ReferenceId = sale.Id,
                UserId = actorUserId,
                Username = actorUsername,
                OccurredAtUtc = occurredAtUtc
            }, ct);
        }

        sale.Status = newStatus;
        sale.Notes = string.IsNullOrWhiteSpace(sale.Notes) ? reason : $"{sale.Notes} | {reason}";

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
