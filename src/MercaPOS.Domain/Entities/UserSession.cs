using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Entities;

/// <summary>
/// Session applicative d'un utilisateur connecté sur un poste Windows.
/// </summary>
public class UserSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAtUtc { get; set; }
    public bool IsLocked { get; set; }
    public SessionEndReason EndReason { get; set; } = SessionEndReason.Active;
    public string MachineName { get; set; } = Environment.MachineName;

    public User? User { get; set; }
}
