using MercaPOS.Application.DTOs;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Tests.TestHarness;

namespace MercaPOS.Tests.Pos;

public class CashReportsTests
{
    [Fact]
    public async Task XReport_And_ZClosure_ComputeExactTotals_ArchiveZ_AndStartNewPeriod()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        var water = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000101"); // 6.00 DH
        var mouse = await ctx.Catalog.FindByBarcodeOrReferenceAsync("INF-002"); // 79.00 DH
        Assert.NotNull(water);
        Assert.NotNull(mouse);

        // Vente 1 : 2x Eau = 12 DH (payé 20 DH espèces, monnaie 8 DH => recette nette espèces = 12 DH)
        await ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
            Lines: [new CartLineInput(water!.Id, water.Name, water.Barcode, 2m, water.SalePrice, 0m, water.VatRate)],
            GlobalDiscount: 0m,
            Payments: [new PaymentPartInput(PaymentMethod.Cash, 20m)]));

        // Vente 2 : 1x Souris = 79 DH (mixte : 50 DH espèces + 29 DH carte)
        await ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
            Lines: [new CartLineInput(mouse!.Id, mouse.Name, mouse.Barcode, 1m, mouse.SalePrice, 0m, mouse.VatRate)],
            GlobalDiscount: 0m,
            Payments:
            [
                new PaymentPartInput(PaymentMethod.Cash, 50m),
                new PaymentPartInput(PaymentMethod.Card, 29m)
            ]));

        // Rapport X en cours avec fond de caisse 100 DH
        var xReport = await ctx.CashReports.GenerateXReportAsync(openingFloat: 100m);
        Assert.False(xReport.IsZReport);
        Assert.Equal(2, xReport.SalesCount);
        Assert.Equal(91.00m, xReport.NetSalesTotal);
        Assert.Equal(62.00m, xReport.CashTotal);
        Assert.Equal(29.00m, xReport.CardTotal);
        Assert.Equal(162.00m, xReport.ExpectedCashInDrawer);

        // Caissier simple ne peut pas clôturer un Z
        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.CashReports.CloseZReportAsync(new CloseZReportRequest(100m, 162m)));

        // Admin clôture le Rapport Z (espèces comptées = 160 DH => écart -2.00 DH)
        await ctx.Auth.LogoutAsync();
        await ctx.Auth.LoginAsync("admin", "Admin@2026!");
        ctx.Clock.Advance(TimeSpan.FromMinutes(1));

        var zReport = await ctx.CashReports.CloseZReportAsync(new CloseZReportRequest(100m, 160m, "Clôture soir"));
        Assert.True(zReport.IsZReport);
        Assert.StartsWith("Z-", zReport.ReportNumber);
        Assert.Equal(91.00m, zReport.NetSalesTotal);
        Assert.Equal(-2.00m, zReport.CashDifference);

        var history = await ctx.CashReports.GetZReportHistoryAsync();
        Assert.Single(history);

        // Le Rapport X suivant repart à 0 pour la nouvelle période
        ctx.Clock.Advance(TimeSpan.FromMinutes(1));
        var nextX = await ctx.CashReports.GenerateXReportAsync(openingFloat: 100m);
        Assert.Equal(0, nextX.SalesCount);
        Assert.Equal(0m, nextX.NetSalesTotal);

        var settings = await ctx.Settings.GetSettingsAsync();
        var formattedZ = ctx.ReceiptFormatter.FormatCashReport(zReport, settings, TicketPaperWidth.Mm80);
        Assert.Contains("RAPPORT Z", formattedZ);
        Assert.Contains(zReport.ReportNumber, formattedZ);
        Assert.Contains("-2.00 DH", formattedZ);
    }
}
