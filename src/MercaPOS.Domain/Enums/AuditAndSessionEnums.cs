namespace MercaPOS.Domain.Enums;

/// <summary>
/// Résultat d'une action enregistrée dans le journal d'activité.
/// </summary>
public enum AuditOutcome
{
    Success = 1,
    Denied = 2,
    Failure = 3
}

/// <summary>
/// Raison de clôture ou d'état d'une session utilisateur.
/// </summary>
public enum SessionEndReason
{
    Active = 0,
    Logout = 1,
    InactivityTimeout = 2,
    ManualLock = 3,
    Forced = 4
}
