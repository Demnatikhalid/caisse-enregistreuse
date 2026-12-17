using System.Globalization;
using System.Text;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.Services;

public sealed class ReceiptFormatter : IReceiptFormatter
{
    public string FormatTextReceipt(Sale sale, StoreSettings settings, TicketPaperWidth width)
    {
        var cols = width == TicketPaperWidth.Mm58 ? 32 : 48;
        var sep = new string('-', cols);
        var eq = new string('=', cols);
        var currency = string.IsNullOrWhiteSpace(settings.CurrencySymbol) ? "DH" : settings.CurrencySymbol;
        var localTime = sale.OccurredAtUtc.ToLocalTime();

        var sb = new StringBuilder();
        AppendCentered(sb, settings.StoreName.ToUpperInvariant(), cols);
        if (!string.IsNullOrWhiteSpace(settings.Address))
        {
            AppendCentered(sb, settings.Address, cols);
        }
        if (!string.IsNullOrWhiteSpace(settings.Phone))
        {
            AppendCentered(sb, $"Tél : {settings.Phone}", cols);
        }
        if (!string.IsNullOrWhiteSpace(settings.LegalInfo))
        {
            AppendCentered(sb, settings.LegalInfo, cols);
        }

        sb.AppendLine(eq);
        sb.AppendLine(FormatPair("Ticket :", sale.TicketNumber, cols));
        sb.AppendLine(FormatPair("Date :", localTime.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture), cols));
        sb.AppendLine(FormatPair("Caissier :", sale.CashierName, cols));
        if (sale.Status != SaleStatus.Completed)
        {
            sb.AppendLine(FormatPair("Statut :", sale.Status.ToString().ToUpperInvariant(), cols));
        }
        sb.AppendLine(sep);

        foreach (var line in sale.Lines)
        {
            sb.AppendLine(Truncate(line.ProductName, cols));
            var qtyText = line.Quantity == decimal.Truncate(line.Quantity)
                ? line.Quantity.ToString("0", CultureInfo.InvariantCulture)
                : line.Quantity.ToString("0.###", CultureInfo.InvariantCulture);
            var left = $"  {qtyText} x {line.UnitPrice:0.00}";
            var right = $"{line.LineTotal:0.00} {currency}";
            sb.AppendLine(FormatPair(left, right, cols));
            if (line.DiscountAmount > 0m)
            {
                sb.AppendLine(FormatPair("  Remise ligne", $"-{line.DiscountAmount:0.00} {currency}", cols));
            }
        }

        sb.AppendLine(sep);
        sb.AppendLine(FormatPair("Sous-total :", $"{sale.Subtotal:0.00} {currency}", cols));
        if (sale.DiscountAmount > 0m)
        {
            sb.AppendLine(FormatPair("Remise :", $"-{sale.DiscountAmount:0.00} {currency}", cols));
        }
        if (settings.IsVatEnabled || sale.TaxAmount > 0m)
        {
            sb.AppendLine(FormatPair("TVA incluse :", $"{sale.TaxAmount:0.00} {currency}", cols));
        }

        sb.AppendLine(eq);
        sb.AppendLine(FormatPair("TOTAL A PAYER :", $"{sale.TotalAmount:0.00} {currency}", cols));
        sb.AppendLine(eq);

        foreach (var p in sale.Payments)
        {
            sb.AppendLine(FormatPair($"Paiement ({FormatMethod(p.Method)}) :", $"{p.Amount:0.00} {currency}", cols));
        }

        sb.AppendLine(FormatPair("Reçu :", $"{sale.AmountTendered:0.00} {currency}", cols));
        sb.AppendLine(FormatPair("Monnaie rendue :", $"{sale.ChangeDue:0.00} {currency}", cols));
        sb.AppendLine(sep);
        AppendCentered(sb, "Merci pour votre visite !", cols);
        AppendCentered(sb, "MercaPOS - Votre commerce, notre priorité.", cols);

        return sb.ToString();
    }

    public string FormatCashReport(CashReportSummaryDto report, StoreSettings settings, TicketPaperWidth width)
    {
        var cols = width == TicketPaperWidth.Mm58 ? 32 : 48;
        var sep = new string('-', cols);
        var eq = new string('=', cols);
        var currency = string.IsNullOrWhiteSpace(settings.CurrencySymbol) ? "DH" : settings.CurrencySymbol;
        var title = report.IsZReport ? "RAPPORT Z (CLOTURE CAISSE)" : "RAPPORT X (ETAT EN COURS)";

        var sb = new StringBuilder();
        AppendCentered(sb, settings.StoreName.ToUpperInvariant(), cols);
        AppendCentered(sb, title, cols);
        sb.AppendLine(eq);
        sb.AppendLine(FormatPair("Numéro :", report.ReportNumber, cols));
        sb.AppendLine(FormatPair("Du :", report.PeriodStartUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture), cols));
        sb.AppendLine(FormatPair("Au :", report.PeriodEndUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture), cols));
        sb.AppendLine(FormatPair("Par :", report.GeneratedBy, cols));
        sb.AppendLine(sep);
        sb.AppendLine(FormatPair("Tickets validés :", report.SalesCount.ToString(CultureInfo.InvariantCulture), cols));
        sb.AppendLine(FormatPair("Annulations :", report.CancelledCount.ToString(CultureInfo.InvariantCulture), cols));
        sb.AppendLine(FormatPair("Remboursements :", report.RefundedCount.ToString(CultureInfo.InvariantCulture), cols));
        sb.AppendLine(sep);
        sb.AppendLine(FormatPair("Brut :", $"{report.GrossSalesTotal:0.00} {currency}", cols));
        sb.AppendLine(FormatPair("Remises :", $"-{report.TotalDiscount:0.00} {currency}", cols));
        sb.AppendLine(FormatPair("TVA incluse :", $"{report.TotalTax:0.00} {currency}", cols));
        sb.AppendLine(eq);
        sb.AppendLine(FormatPair("TOTAL NET :", $"{report.NetSalesTotal:0.00} {currency}", cols));
        sb.AppendLine(eq);
        sb.AppendLine(FormatPair("Espèces :", $"{report.CashTotal:0.00} {currency}", cols));
        sb.AppendLine(FormatPair("Carte bancaire :", $"{report.CardTotal:0.00} {currency}", cols));
        sb.AppendLine(FormatPair("Autre :", $"{report.OtherTotal:0.00} {currency}", cols));
        sb.AppendLine(sep);
        sb.AppendLine(FormatPair("Fond de caisse :", $"{report.OpeningFloat:0.00} {currency}", cols));
        sb.AppendLine(FormatPair("Espèces attendues :", $"{report.ExpectedCashInDrawer:0.00} {currency}", cols));
        if (report.IsZReport)
        {
            sb.AppendLine(FormatPair("Espèces comptées :", $"{report.DeclaredCash:0.00} {currency}", cols));
            sb.AppendLine(FormatPair("Ecart caisse :", $"{report.CashDifference:0.00} {currency}", cols));
        }
        sb.AppendLine(sep);
        AppendCentered(sb, "MercaPOS - Votre commerce, notre priorité.", cols);

        return sb.ToString();
    }

    private static string FormatMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Espèces",
        PaymentMethod.Card => "Carte",
        PaymentMethod.Other => "Autre",
        PaymentMethod.Mixed => "Mixte",
        _ => method.ToString()
    };

    private static void AppendCentered(StringBuilder sb, string text, int cols)
    {
        var clean = text.Trim();
        if (clean.Length >= cols)
        {
            sb.AppendLine(clean[..cols]);
            return;
        }
        var pad = (cols - clean.Length) / 2;
        sb.AppendLine(new string(' ', pad) + clean);
    }

    private static string FormatPair(string left, string right, int cols)
    {
        var spaces = cols - left.Length - right.Length;
        if (spaces >= 1)
        {
            return left + new string(' ', spaces) + right;
        }
        var maxLeft = Math.Max(4, cols - right.Length - 1);
        return Truncate(left, maxLeft) + " " + right;
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}

public sealed class PendingCartResumeBuffer : IPendingCartResumeBuffer
{
    private HeldCartPayload? _pending;

    public void Set(HeldCartPayload payload) => _pending = payload;

    public HeldCartPayload? Consume()
    {
        var value = _pending;
        _pending = null;
        return value;
    }
}
