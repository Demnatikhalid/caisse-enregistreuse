using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Interfaces;

/// <summary>
/// Abstraction d'horloge pour garantir la testabilité des sessions, verrouillages et dates.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>
/// Service de hachage cryptographique des mots de passe (aucun stockage en clair).
/// </summary>
public interface IPasswordHasher
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string plainPassword, string storedHash);
}

/// <summary>
/// Contexte de session courant partagé entre l'interface et les services métier.
/// </summary>
public interface ICurrentSessionContext
{
    User? CurrentUser { get; }
    UserSession? CurrentSession { get; }
    bool IsAuthenticated { get; }
    bool IsLocked { get; }
    IReadOnlySet<PermissionCode> EffectivePermissions { get; }

    void SetSession(User user, UserSession session, IReadOnlySet<PermissionCode> permissions);
    void SetLocked(bool isLocked);
    void UpdatePermissions(IReadOnlySet<PermissionCode> permissions);
    void Clear();
}
