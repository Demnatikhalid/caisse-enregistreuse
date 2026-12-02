using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Entities;

/// <summary>
/// Paramètres généraux du commerce local (Maroc / MAD / DH par défaut).
/// </summary>
public class StoreSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string StoreName { get; set; } = "Mon Commerce";
    public string Slogan { get; set; } = "Votre commerce, notre priorité.";
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string LegalInfo { get; set; } = string.Empty;
    public string? LogoPath { get; set; }

    public string Country { get; set; } = "Maroc";
    public string CurrencyCode { get; set; } = "MAD";
    public string CurrencySymbol { get; set; } = "DH";
    public string Language { get; set; } = "fr-MA";
    public string DateFormat { get; set; } = "dd/MM/yyyy";

    public bool IsVatEnabled { get; set; } = false;
    public decimal DefaultVatRate { get; set; } = 20.00m;
    public BusinessSector Sector { get; set; } = BusinessSector.GeneralRetail;

    public int InactivityTimeoutMinutes { get; set; } = 15;
    public int MaxFailedLoginAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 10;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
