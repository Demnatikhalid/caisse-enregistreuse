namespace MercaPOS.Domain.Enums;

/// <summary>
/// Rôles principaux définissant l'espace et les capacités de base d'un utilisateur.
/// </summary>
public enum UserRole
{
    /// <summary>
    /// Caissier : vente, encaissement et consultation autorisée uniquement.
    /// </summary>
    User = 1,

    /// <summary>
    /// Propriétaire / Gestionnaire : administration commerciale complète.
    /// </summary>
    Admin = 2,

    /// <summary>
    /// Technicien : installation, configuration matérielle, maintenance et licences.
    /// </summary>
    Technician = 3
}
