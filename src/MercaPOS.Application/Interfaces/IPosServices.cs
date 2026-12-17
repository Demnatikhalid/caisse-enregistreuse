using MercaPOS.Application.DTOs;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.Interfaces;

public interface ICatalogService
{
    Task<IReadOnlyList<Category>> GetCategoriesAsync(bool activeOnly = true, CancellationToken ct = default);
    Task<Category> CreateCategoryAsync(string name, string colorHex = "#2463C5", CancellationToken ct = default);
    Task<IReadOnlyList<Product>> SearchProductsAsync(string? query, Guid? categoryId = null, bool activeOnly = true, CancellationToken ct = default);
    Task<Product?> FindByBarcodeOrReferenceAsync(string code, CancellationToken ct = default);
    Task<Product> SaveProductAsync(SaveProductRequest request, CancellationToken ct = default);
    Task SetProductActiveAsync(Guid productId, bool isActive, CancellationToken ct = default);
}

public interface IPosSaleService
{
    Task<CompleteSaleResult> CompleteSaleAsync(CompleteSaleRequest request, CancellationToken ct = default);
    Task<HeldCart> HoldCartAsync(string? label, HeldCartPayload payload, CancellationToken ct = default);
    Task<IReadOnlyList<HeldCart>> GetHeldCartsAsync(CancellationToken ct = default);
    Task<HeldCartPayload> ResumeHeldCartAsync(Guid heldCartId, CancellationToken ct = default);
    Task DeleteHeldCartAsync(Guid heldCartId, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetSalesHistoryAsync(string? ticketQuery = null, int maxResults = 100, CancellationToken ct = default);
    Task<Sale?> GetSaleDetailsAsync(Guid saleId, CancellationToken ct = default);
    Task CancelSaleAsync(Guid saleId, string reason, CancellationToken ct = default);
    Task RefundSaleAsync(Guid saleId, string reason, CancellationToken ct = default);
}

public interface IReceiptFormatter
{
    string FormatTextReceipt(Sale sale, StoreSettings settings, TicketPaperWidth width);
    string FormatCashReport(CashReportSummaryDto report, StoreSettings settings, TicketPaperWidth width);
}

/// <summary>
/// Permet de transférer un panier repris depuis "Ventes en attente" vers l'écran Caisse.
/// </summary>
public interface IPendingCartResumeBuffer
{
    HeldCartPayload? Consume();
    void Set(HeldCartPayload payload);
}
