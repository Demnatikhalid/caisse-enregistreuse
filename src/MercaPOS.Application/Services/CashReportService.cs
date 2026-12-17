using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Domain.Services;

namespace MercaPOS.Application.Services;

public sealed class CashReportService : ICashReportService
{
    private readonly ICashReportRepository _repository;
    private readonly IPermissionService _permissionService;
    private readonly IAuditService _auditService;
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IClock _clock;

    public CashReportService(
        ICashReportRepository repository,
        IPermissionService permissionService,
        IAuditService auditService,
        ICurrentSessionContext sessionContext,
        IClock clock)
    {
        _repository = repository;
        _permissionService = permissionService;
        _auditService = auditService;
        _sessionContext = sessionContext;
        _clock = clock;
    }

    public async Task<CashReportSummaryDto> GenerateXReportAsync(decimal openingFloat = 0m, CancellationToken ct = default)
    {
        if (!_permissionService.HasPermission(PermissionCode.ReportsView))
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosViewOwnHistory, "Report.X", "CashRegister", ct);
        }

        var now = _clock.UtcNow;
        var periodStart = await _repository.GetLastZReportEndUtcAsync(ct) ?? now.Date;
        var agg = await _repository.ComputePeriodSalesTotalsAsync(periodStart, now, ct);

        var cleanFloat = PosPriceCalculator.RoundMoney(Math.Max(0m, openingFloat));
        var expectedCash = PosPriceCalculator.RoundMoney(cleanFloat + agg.CashTotal);

        return new CashReportSummaryDto(
            IsZReport: false,
            ReportNumber: $"X-{now.ToLocalTime():yyyyMMdd-HHmm}",
            PeriodStartUtc: periodStart,
            PeriodEndUtc: now,
            GeneratedAtUtc: now,
            GeneratedBy: _sessionContext.CurrentUser?.FullName ?? "Opérateur",
            SalesCount: agg.SalesCount,
            CancelledCount: agg.CancelledCount,
            RefundedCount: agg.RefundedCount,
            GrossSalesTotal: agg.GrossSalesTotal,
            TotalDiscount: agg.TotalDiscount,
            TotalTax: agg.TotalTax,
            NetSalesTotal: agg.NetSalesTotal,
            CashTotal: agg.CashTotal,
            CardTotal: agg.CardTotal,
            OtherTotal: agg.OtherTotal,
            OpeningFloat: cleanFloat,
            ExpectedCashInDrawer: expectedCash,
            DeclaredCash: expectedCash,
            CashDifference: 0m,
            Notes: null);
    }

    public async Task<CashReportSummaryDto> CloseZReportAsync(CloseZReportRequest request, CancellationToken ct = default)
    {
        if (!_permissionService.HasPermission(PermissionCode.ReportsView))
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosViewAllHistory, "Report.ZClose", "CashRegister", ct);
        }

        var user = _sessionContext.CurrentUser ?? throw new DomainException("Session invalide.");
        if (request.OpeningFloat < 0m || request.DeclaredCash < 0m)
        {
            throw new DomainException("Les montants de fond de caisse et d'espèces comptées ne peuvent pas être négatifs.");
        }

        var now = _clock.UtcNow;
        var periodStart = await _repository.GetLastZReportEndUtcAsync(ct) ?? now.Date;
        var agg = await _repository.ComputePeriodSalesTotalsAsync(periodStart, now, ct);
        var reportNumber = await _repository.GetNextZReportNumberAsync(now, ct);

        var openingFloat = PosPriceCalculator.RoundMoney(request.OpeningFloat);
        var declaredCash = PosPriceCalculator.RoundMoney(request.DeclaredCash);
        var expectedCash = PosPriceCalculator.RoundMoney(openingFloat + agg.CashTotal);
        var diff = PosPriceCalculator.RoundMoney(declaredCash - expectedCash);

        var entity = new CashClosureReport
        {
            Id = Guid.NewGuid(),
            ReportNumber = reportNumber,
            PeriodStartUtc = periodStart,
            PeriodEndUtc = now,
            ClosedAtUtc = now,
            ClosedByUserId = user.Id,
            ClosedByUsername = user.Username,
            SalesCount = agg.SalesCount,
            CancelledCount = agg.CancelledCount,
            RefundedCount = agg.RefundedCount,
            GrossSalesTotal = agg.GrossSalesTotal,
            TotalDiscount = agg.TotalDiscount,
            TotalTax = agg.TotalTax,
            NetSalesTotal = agg.NetSalesTotal,
            CashTotal = agg.CashTotal,
            CardTotal = agg.CardTotal,
            OtherTotal = agg.OtherTotal,
            OpeningFloat = openingFloat,
            DeclaredCash = declaredCash,
            CashDifference = diff,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        await _repository.AddZReportAsync(entity, ct);
        await _auditService.LogAsync(
            "Report.ZClose",
            $"ZReport:{entity.ReportNumber}",
            AuditOutcome.Success,
            newValue: $"Net={entity.NetSalesTotal:0.00} DH | Écart={entity.CashDifference:0.00} DH",
            ct: ct);

        return new CashReportSummaryDto(
            IsZReport: true,
            ReportNumber: entity.ReportNumber,
            PeriodStartUtc: entity.PeriodStartUtc,
            PeriodEndUtc: entity.PeriodEndUtc,
            GeneratedAtUtc: entity.ClosedAtUtc,
            GeneratedBy: user.FullName,
            SalesCount: entity.SalesCount,
            CancelledCount: entity.CancelledCount,
            RefundedCount: entity.RefundedCount,
            GrossSalesTotal: entity.GrossSalesTotal,
            TotalDiscount: entity.TotalDiscount,
            TotalTax: entity.TotalTax,
            NetSalesTotal: entity.NetSalesTotal,
            CashTotal: entity.CashTotal,
            CardTotal: entity.CardTotal,
            OtherTotal: entity.OtherTotal,
            OpeningFloat: entity.OpeningFloat,
            ExpectedCashInDrawer: expectedCash,
            DeclaredCash: entity.DeclaredCash,
            CashDifference: entity.CashDifference,
            Notes: entity.Notes);
    }

    public async Task<IReadOnlyList<CashClosureReport>> GetZReportHistoryAsync(CancellationToken ct = default)
    {
        if (!_permissionService.HasPermission(PermissionCode.ReportsView))
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosViewAllHistory, "Report.ZHistory", "CashRegister", ct);
        }

        return await _repository.GetZReportHistoryAsync(50, ct);
    }
}
