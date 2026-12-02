using MercaPOS.Licensing.Models;

namespace MercaPOS.Licensing.Interfaces;

/// <summary>
/// Contrat local de vérification de licence (implémentation complète prévue en Phase 6).
/// </summary>
public interface ILicenseStatusProvider
{
    LicenseStateSnapshot GetCurrentStatus();
    string GetMachineReference();
}
