using MercaPOS.Licensing.Interfaces;
using MercaPOS.Licensing.Models;

namespace MercaPOS.Licensing.Services;

/// <summary>
/// Fournisseur local initial avant activation commerciale (Phase 6 complétera la signature et le serveur).
/// </summary>
public sealed class LocalLicenseStatusProvider : ILicenseStatusProvider
{
    public LicenseStateSnapshot GetCurrentStatus() =>
        new(
            LicenseId: null,
            CustomerName: "Poste en phase d'installation / développement",
            Edition: LicenseEdition.Pro,
            Status: LicenseStatus.NotActivated,
            ActivatedAtUtc: null,
            ExpiresAtUtc: null,
            IsOfflineGraceActive: true,
            SummaryMessage: "Module licence prêt (activation serveur & signature asymétrique prévues en Phase 6).");

    public string GetMachineReference() => $"{Environment.MachineName} ({Environment.OSVersion.VersionString})";
}
