using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Entities;

/// <summary>
/// Représente un compte utilisateur (caissier, administrateur ou technicien).
/// </summary>
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsActive { get; set; } = true;
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<UserPermission> Permissions { get; set; } = new List<UserPermission>();
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
}
