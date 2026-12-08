using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.DTOs;

public sealed record CartLineInput(
    Guid? ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineDiscount,
    decimal VatRate,
    bool IsPriceModified = false);

public sealed record PaymentPartInput(
    PaymentMethod Method,
    decimal Amount,
    string? Reference = null);

public sealed record CompleteSaleRequest(
    IReadOnlyList<CartLineInput> Lines,
    decimal GlobalDiscount,
    IReadOnlyList<PaymentPartInput> Payments,
    string? Notes = null);

public sealed record SaveProductRequest(
    Guid? Id,
    string? Barcode,
    string Reference,
    string Name,
    string Description,
    Guid CategoryId,
    decimal PurchasePrice,
    decimal SalePrice,
    decimal StockQuantity,
    decimal MinStockAlert,
    string Unit,
    decimal VatRate,
    bool TrackStock,
    bool IsActive);

public sealed record HeldCartPayload(
    IReadOnlyList<CartLineInput> Lines,
    decimal GlobalDiscount,
    string? Notes);

public sealed record CompleteSaleResult(
    Sale Sale,
    IReadOnlyList<string> LowStockWarnings);
