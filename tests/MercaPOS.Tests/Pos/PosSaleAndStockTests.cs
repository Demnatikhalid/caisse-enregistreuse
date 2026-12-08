using MercaPOS.Application.DTOs;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Services;
using MercaPOS.Tests.TestHarness;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Tests.Pos;

public class PosSaleAndStockTests
{
    [Fact]
    public void DecimalPriceCalculator_ComputesExactAmountsWithoutRoundingDrift()
    {
        Assert.Equal(38.50m, PosPriceCalculator.ComputeLineTotal(19.25m, 2m, 0m));
        Assert.Equal(11.50m, PosPriceCalculator.ComputeChangeDue(38.50m, 50m));
        Assert.Equal(0m, PosPriceCalculator.ComputeChangeDue(50m, 40m));
        Assert.Equal(20.00m, PosPriceCalculator.ComputeIncludedTaxFromTtc(120.00m, 20m));
    }

    [Fact]
    public async Task CompleteSale_WithCash_DeductsStockAtomically_ComputesChange_AndRecordsMovement()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        var water = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000101");
        Assert.NotNull(water);
        var initialStock = water!.StockQuantity;

        var result = await ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
            Lines: [new CartLineInput(water.Id, water.Name, water.Barcode, 3m, water.SalePrice, 0m, water.VatRate)],
            GlobalDiscount: 0m,
            Payments: [new PaymentPartInput(PaymentMethod.Cash, 50m)]));

        Assert.Equal(18.00m, result.Sale.TotalAmount);
        Assert.Equal(50.00m, result.Sale.AmountTendered);
        Assert.Equal(32.00m, result.Sale.ChangeDue);
        Assert.Equal(PaymentMethod.Cash, result.Sale.PrimaryPaymentMethod);

        var reloaded = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000101");
        Assert.Equal(initialStock - 3m, reloaded!.StockQuantity);

        await using var db = ctx.Db;
        var movement = await db.StockMovements.FirstAsync(m => m.ReferenceId == result.Sale.Id);
        Assert.Equal(StockMovementType.Sale, movement.MovementType);
        Assert.Equal(-3m, movement.QuantityDelta);
    }

    [Fact]
    public async Task CompleteSale_WithMixedPayment_AndInsufficientStockRollsBackCompletely()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        var mouse = await ctx.Catalog.FindByBarcodeOrReferenceAsync("INF-002");
        Assert.NotNull(mouse);

        // Stock insuffisant => transaction annulée, aucune vente créée
        await Assert.ThrowsAsync<DomainException>(() =>
            ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
                Lines: [new CartLineInput(mouse!.Id, mouse.Name, mouse.Barcode, 999m, mouse.SalePrice, 0m, mouse.VatRate)],
                GlobalDiscount: 0m,
                Payments: [new PaymentPartInput(PaymentMethod.Card, 99999m)])));

        await using var db = ctx.Db;
        Assert.Equal(0, await db.Sales.CountAsync());

        // Paiement mixte valide (50 DH espèces + 29 DH carte = 79 DH)
        var mixed = await ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
            Lines: [new CartLineInput(mouse!.Id, mouse.Name, mouse.Barcode, 1m, mouse.SalePrice, 0m, mouse.VatRate)],
            GlobalDiscount: 0m,
            Payments:
            [
                new PaymentPartInput(PaymentMethod.Cash, 50m),
                new PaymentPartInput(PaymentMethod.Card, 29m, "TPE-8891")
            ]));

        Assert.Equal(PaymentMethod.Mixed, mixed.Sale.PrimaryPaymentMethod);
        Assert.Equal(79.00m, mixed.Sale.TotalAmount);
        Assert.Equal(0m, mixed.Sale.ChangeDue);
        Assert.Equal(2, mixed.Sale.Payments.Count);
    }

    [Fact]
    public async Task Cashier_CannotDiscountOrCancelWithoutPermission_AdminCanCancelAndRestoreStock()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        var tea = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000201");
        Assert.NotNull(tea);

        // Caissier ne peut pas appliquer de remise sans PosDiscount
        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
                Lines: [new CartLineInput(tea!.Id, tea.Name, tea.Barcode, 1m, tea.SalePrice, 2m, tea.VatRate)],
                GlobalDiscount: 0m,
                Payments: [new PaymentPartInput(PaymentMethod.Cash, 20m)])));

        var completed = await ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
            Lines: [new CartLineInput(tea!.Id, tea.Name, tea.Barcode, 2m, tea.SalePrice, 0m, tea.VatRate)],
            GlobalDiscount: 0m,
            Payments: [new PaymentPartInput(PaymentMethod.Cash, 40m)]));

        // Caissier ne peut pas annuler une vente validée sans PosCancelSale
        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.PosSale.CancelSaleAsync(completed.Sale.Id, "Erreur client"));

        // L'admin annule et le stock est restauré + tracé
        await ctx.Auth.LogoutAsync();
        await ctx.Auth.LoginAsync("admin", "Admin@2026!");
        await ctx.PosSale.CancelSaleAsync(completed.Sale.Id, "Erreur de saisie confirmée");

        var afterRestore = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000201");
        Assert.Equal(tea.StockQuantity, afterRestore!.StockQuantity);

        var reloadedSale = await ctx.PosSale.GetSaleDetailsAsync(completed.Sale.Id);
        Assert.Equal(SaleStatus.Cancelled, reloadedSale!.Status);
    }

    [Fact]
    public async Task HoldAndResumeCart_PreservesItemsAndDeletesHeldEntryOnResume()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        var milk = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000301");
        Assert.NotNull(milk);

        var held = await ctx.PosSale.HoldCartAsync("Client 1", new HeldCartPayload(
            [new CartLineInput(milk!.Id, milk.Name, milk.Barcode, 2m, milk.SalePrice, 0m, milk.VatRate)],
            0m,
            null));

        var list = await ctx.PosSale.GetHeldCartsAsync();
        Assert.Single(list);

        var resumed = await ctx.PosSale.ResumeHeldCartAsync(held.Id);
        Assert.Single(resumed.Lines);
        Assert.Equal(2m, resumed.Lines[0].Quantity);

        Assert.Empty(await ctx.PosSale.GetHeldCartsAsync());
    }

    [Fact]
    public async Task ReceiptFormatter_Formats58mmAnd80mmTicketsWithStoreInfoAndTotals()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        var item = await ctx.Catalog.FindByBarcodeOrReferenceAsync("6111035000101");
        var completed = await ctx.PosSale.CompleteSaleAsync(new CompleteSaleRequest(
            Lines: [new CartLineInput(item!.Id, item.Name, item.Barcode, 2m, item.SalePrice, 0m, item.VatRate)],
            GlobalDiscount: 0m,
            Payments: [new PaymentPartInput(PaymentMethod.Cash, 20m)]));

        var settings = await ctx.Settings.GetSettingsAsync();

        var ticket58 = ctx.ReceiptFormatter.FormatTextReceipt(completed.Sale, settings, TicketPaperWidth.Mm58);
        var ticket80 = ctx.ReceiptFormatter.FormatTextReceipt(completed.Sale, settings, TicketPaperWidth.Mm80);

        Assert.Contains(completed.Sale.TicketNumber, ticket58);
        Assert.Contains("12.00 DH", ticket58);
        Assert.Contains("8.00 DH", ticket58);
        Assert.Contains(completed.Sale.TicketNumber, ticket80);
        Assert.Contains("Merci pour votre visite", ticket80);
    }
}
