namespace MercaPOS.Licensing.Models;

public enum LicenseEdition
{
    Basic = 1,
    Pro = 2,
    Annual = 3,
    Permanent = 4
}

public enum LicenseStatus
{
    NotActivated = 0,
    Valid = 1,
    GracePeriod = 2,
    Expired = 3,
    Suspended = 4,
    InvalidSignature = 5,
    HardwareMismatch = 6
}

public sealed record LicenseStateSnapshot(
    string? LicenseId,
    string? CustomerName,
    LicenseEdition Edition,
    LicenseStatus Status,
    DateTime? ActivatedAtUtc,
    DateTime? ExpiresAtUtc,
    bool IsOfflineGraceActive,
    string SummaryMessage);
