using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Entities;

/// <summary>
/// Surcharge explicite d'une permission pour un utilisateur donné (accordée ou révoquée).
/// </summary>
public class UserPermission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public PermissionCode Permission { get; set; }
    public bool IsGranted { get; set; }
    public DateTime GrantedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? GrantedByUserId { get; set; }

    public User? User { get; set; }
}
