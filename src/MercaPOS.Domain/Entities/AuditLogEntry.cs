using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Entities;

/// <summary>
/// Entrée immuable du journal d'activité métier et sécurité.
/// </summary>
public class AuditLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? UserId { get; set; }
    public string? Username { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TargetObject { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public AuditOutcome Outcome { get; set; } = AuditOutcome.Success;
    public string? Details { get; set; }
}
