namespace MercaPOS.Domain.Services;

/// <summary>
/// Calculs monétaires exacts en décimal (MAD / DH), sans flottants.
/// </summary>
public static class PosPriceCalculator
{
    public static decimal RoundMoney(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal RoundQuantity(decimal value) =>
        decimal.Round(value, 3, MidpointRounding.AwayFromZero);

    public static decimal ComputeLineGross(decimal unitPrice, decimal quantity) =>
        RoundMoney(unitPrice * quantity);

    public static decimal ComputeLineTotal(decimal unitPrice, decimal quantity, decimal lineDiscount)
    {
        var gross = ComputeLineGross(unitPrice, quantity);
        var clampedDiscount = Math.Clamp(RoundMoney(lineDiscount), 0m, gross);
        return RoundMoney(gross - clampedDiscount);
    }

    /// <summary>
    /// Calcule la part TVA incluse dans un montant TTC (convention commerce de détail Maroc).
    /// </summary>
    public static decimal ComputeIncludedTaxFromTtc(decimal ttcAmount, decimal vatRatePercent)
    {
        if (ttcAmount <= 0m || vatRatePercent <= 0m)
        {
            return 0m;
        }

        var divisor = 1m + (vatRatePercent / 100m);
        var ht = ttcAmount / divisor;
        return RoundMoney(ttcAmount - ht);
    }

    public static decimal ComputeChangeDue(decimal totalAmount, decimal amountTendered)
    {
        if (amountTendered <= totalAmount)
        {
            return 0m;
        }

        return RoundMoney(amountTendered - totalAmount);
    }
}
