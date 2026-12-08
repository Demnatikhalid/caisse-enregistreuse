using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Entities;

public class StockMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public StockMovementType MovementType { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid? ReferenceId { get; set; }
    public Guid? UserId { get; set; }
    public string? Username { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
