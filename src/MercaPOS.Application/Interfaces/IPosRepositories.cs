using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(bool activeOnly = true, CancellationToken ct = default);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Category category, CancellationToken ct = default);
    Task UpdateAsync(Category category, CancellationToken ct = default);
}

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> SearchAsync(
        string? query,
        Guid? categoryId = null,
        bool activeOnly = true,
        int maxResults = 120,
        CancellationToken ct = default);

    Task<Product?> FindByBarcodeOrReferenceAsync(string code, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsBarcodeAsync(string barcode, Guid? excludeProductId = null, CancellationToken ct = default);
    Task<bool> ExistsReferenceAsync(string reference, Guid? excludeProductId = null, CancellationToken ct = default);
    Task AddAsync(Product product, StockMovement? initialMovement, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
}

public interface IHeldCartRepository
{
    Task<IReadOnlyList<HeldCart>> GetAllAsync(Guid? cashierUserId = null, CancellationToken ct = default);
    Task<HeldCart?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(HeldCart cart, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface ISaleRepository
{
    Task<string> GenerateNextTicketNumberAsync(DateTime utcNow, CancellationToken ct = default);

    Task<CompleteSaleTransactionOutcome> CompleteSaleAtomicAsync(
        Sale sale,
        IReadOnlyList<(Guid ProductId, decimal QuantityToDeduct)> stockDeductions,
        CancellationToken ct = default);

    Task<IReadOnlyList<Sale>> GetHistoryAsync(
        Guid? filterCashierUserId,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        string? ticketQuery = null,
        int maxResults = 150,
        CancellationToken ct = default);

    Task<Sale?> GetByIdWithDetailsAsync(Guid saleId, CancellationToken ct = default);

    Task UpdateStatusWithStockRestoreAtomicAsync(
        Guid saleId,
        SaleStatus newStatus,
        StockMovementType movementType,
        string reason,
        Guid? actorUserId,
        string? actorUsername,
        DateTime occurredAtUtc,
        CancellationToken ct = default);
}

public sealed record CompleteSaleTransactionOutcome(
    Sale Sale,
    IReadOnlyList<string> LowStockWarnings);
