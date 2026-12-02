using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Application.Services;

/// <summary>
/// Contexte de session actif pour l'instance applicative courante.
/// </summary>
public sealed class CurrentSessionContext : ICurrentSessionContext
{
    private HashSet<PermissionCode> _permissions = [];

    public User? CurrentUser { get; private set; }
    public UserSession? CurrentSession { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null && CurrentSession is not null;
    public bool IsLocked { get; private set; }
    public IReadOnlySet<PermissionCode> EffectivePermissions => _permissions;

    public void SetSession(User user, UserSession session, IReadOnlySet<PermissionCode> permissions)
    {
        CurrentUser = user;
        CurrentSession = session;
        IsLocked = session.IsLocked;
        _permissions = new HashSet<PermissionCode>(permissions);
    }

    public void SetLocked(bool isLocked)
    {
        IsLocked = isLocked;
        if (CurrentSession is not null)
        {
            CurrentSession.IsLocked = isLocked;
        }
    }

    public void UpdatePermissions(IReadOnlySet<PermissionCode> permissions)
    {
        _permissions = new HashSet<PermissionCode>(permissions);
    }

    public void Clear()
    {
        CurrentUser = null;
        CurrentSession = null;
        IsLocked = false;
        _permissions = [];
    }
}
