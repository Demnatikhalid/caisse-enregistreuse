namespace MercaPOS.Application.DTOs;

public sealed record CashReportSummaryDto(
    bool IsZReport,
    string ReportNumber,
    DateTime PeriodStartUtc,
    DateTime PeriodEndUtc,
    DateTime GeneratedAtUtc,
    string GeneratedBy,
    int SalesCount,
    int CancelledCount,
    int RefundedCount,
    decimal GrossSalesTotal,
    decimal TotalDiscount,
    decimal TotalTax,
    decimal NetSalesTotal,
    decimal CashTotal,
    decimal CardTotal,
    decimal OtherTotal,
    decimal OpeningFloat,
    decimal ExpectedCashInDrawer,
    decimal DeclaredCash,
    decimal CashDifference,
    string? Notes);

public sealed record CloseZReportRequest(
    decimal OpeningFloat,
    decimal DeclaredCash,
    string? Notes = null);
