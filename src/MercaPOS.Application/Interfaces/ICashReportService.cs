using MercaPOS.Application.DTOs;
using MercaPOS.Domain.Entities;

namespace MercaPOS.Application.Interfaces;

public interface ICashReportRepository
{
    Task<DateTime?> GetLastZReportEndUtcAsync(CancellationToken ct = default);
    Task<string> GetNextZReportNumberAsync(DateTime utcNow, CancellationToken ct = default);
    Task<PeriodSalesAggregation> ComputePeriodSalesTotalsAsync(DateTime periodStartUtc, DateTime periodEndUtc, CancellationToken ct = default);
    Task AddZReportAsync(CashClosureReport report, CancellationToken ct = default);
    Task<IReadOnlyList<CashClosureReport>> GetZReportHistoryAsync(int maxCount = 50, CancellationToken ct = default);
}

public sealed record PeriodSalesAggregation(
    int SalesCount,
    int CancelledCount,
    int RefundedCount,
    decimal GrossSalesTotal,
    decimal TotalDiscount,
    decimal TotalTax,
    decimal NetSalesTotal,
    decimal CashTotal,
    decimal CardTotal,
    decimal OtherTotal);

public interface ICashReportService
{
    Task<CashReportSummaryDto> GenerateXReportAsync(decimal openingFloat = 0m, CancellationToken ct = default);
    Task<CashReportSummaryDto> CloseZReportAsync(CloseZReportRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<CashClosureReport>> GetZReportHistoryAsync(CancellationToken ct = default);
}
