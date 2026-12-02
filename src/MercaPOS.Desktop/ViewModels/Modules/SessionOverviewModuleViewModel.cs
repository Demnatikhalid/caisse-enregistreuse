using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class SessionOverviewModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly ICurrentSessionContext _sessionContext;

    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _roleName = string.Empty;
    [ObservableProperty] private string _machineName = Environment.MachineName;
    [ObservableProperty] private string _sessionStartedAt = string.Empty;

    public ObservableCollection<string> Permissions { get; } = [];

    public SessionOverviewModuleViewModel(ICurrentSessionContext sessionContext)
    {
        _sessionContext = sessionContext;
    }

    public Task InitializeAsync()
    {
        var user = _sessionContext.CurrentUser;
        var session = _sessionContext.CurrentSession;

        FullName = user?.FullName ?? "-";
        Username = user?.Username ?? "-";
        RoleName = user?.Role.ToString() ?? "-";
        MachineName = session?.MachineName ?? Environment.MachineName;
        SessionStartedAt = session is not null
            ? session.StartedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss")
            : "-";

        Permissions.Clear();
        foreach (var perm in _sessionContext.EffectivePermissions.OrderBy(p => p.ToString()))
        {
            Permissions.Add(perm.ToString());
        }

        return Task.CompletedTask;
    }
}
