using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Infrastructure.Persistence;

public sealed class CashReportRepository : ICashReportRepository
{
    private readonly IDbContextFactory<MercaPosDbContext> _dbFactory;

    public CashReportRepository(IDbContextFactory<MercaPosDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<DateTime?> GetLastZReportEndUtcAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.CashClosureReports
            .AsNoTracking()
            .OrderByDescending(r => r.PeriodEndUtc)
            .Select(r => (DateTime?)r.PeriodEndUtc)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<string> GetNextZReportNumberAsync(DateTime utcNow, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var prefix = $"Z-{utcNow.ToLocalTime():yyyyMMdd}-";
        var count = await db.CashClosureReports.CountAsync(r => r.ReportNumber.StartsWith(prefix), ct);
        return $"{prefix}{count + 1:0000}";
    }

    public async Task<PeriodSalesAggregation> ComputePeriodSalesTotalsAsync(
        DateTime periodStartUtc,
        DateTime periodEndUtc,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var sales = await db.Sales
            .AsNoTracking()
            .Include(s => s.Payments)
            .Where(s => s.OccurredAtUtc >= periodStartUtc && s.OccurredAtUtc <= periodEndUtc)
            .ToListAsync(ct);

        var completed = sales.Where(s => s.Status == SaleStatus.Completed).ToList();
        var cancelledCount = sales.Count(s => s.Status == SaleStatus.Cancelled);
        var refundedCount = sales.Count(s => s.Status == SaleStatus.Refunded);

        decimal gross = PosPriceCalculator.RoundMoney(completed.Sum(s => s.Subtotal));
        decimal discount = PosPriceCalculator.RoundMoney(completed.Sum(s => s.DiscountAmount));
        decimal tax = PosPriceCalculator.RoundMoney(completed.Sum(s => s.TaxAmount));
        decimal net = PosPriceCalculator.RoundMoney(completed.Sum(s => s.TotalAmount));

        decimal cash = 0m;
        decimal card = 0m;
        decimal other = 0m;

        foreach (var sale in completed)
        {
            foreach (var payment in sale.Payments)
            {
                switch (payment.Method)
                {
                    case PaymentMethod.Cash:
                        // Pour les paiements en espèces avec monnaie rendue, la recette nette en caisse = montant - monnaie rendue.
                        var netCash = PosPriceCalculator.RoundMoney(payment.Amount - sale.ChangeDue);
                        cash = PosPriceCalculator.RoundMoney(cash + Math.Max(0m, netCash));
                        break;
                    case PaymentMethod.Card:
                        card = PosPriceCalculator.RoundMoney(card + payment.Amount);
                        break;
                    default:
                        other = PosPriceCalculator.RoundMoney(other + payment.Amount);
                        break;
                }
            }
        }

        return new PeriodSalesAggregation(
            completed.Count,
            cancelledCount,
            refundedCount,
            gross,
            discount,
            tax,
            net,
            cash,
            card,
            other);
    }

    public async Task AddZReportAsync(CashClosureReport report, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.CashClosureReports.AddAsync(report, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CashClosureReport>> GetZReportHistoryAsync(int maxCount = 50, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.CashClosureReports
            .AsNoTracking()
            .OrderByDescending(r => r.ClosedAtUtc)
            .Take(Math.Clamp(maxCount, 1, 200))
            .ToListAsync(ct);
    }
}
