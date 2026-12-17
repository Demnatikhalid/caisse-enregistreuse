namespace MercaPOS.Domain.Entities;

/// <summary>
/// Clôture de caisse (Rapport Z) archivée pour une période donnée.
/// </summary>
public class CashClosureReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ReportNumber { get; set; } = string.Empty;
    public DateTime PeriodStartUtc { get; set; }
    public DateTime PeriodEndUtc { get; set; }
    public DateTime ClosedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid ClosedByUserId { get; set; }
    public string ClosedByUsername { get; set; } = string.Empty;

    public int SalesCount { get; set; }
    public int CancelledCount { get; set; }
    public int RefundedCount { get; set; }

    public decimal GrossSalesTotal { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal TotalTax { get; set; }
    public decimal NetSalesTotal { get; set; }

    public decimal CashTotal { get; set; }
    public decimal CardTotal { get; set; }
    public decimal OtherTotal { get; set; }

    public decimal OpeningFloat { get; set; }
    public decimal DeclaredCash { get; set; }
    public decimal CashDifference { get; set; }
    public string? Notes { get; set; }
}
