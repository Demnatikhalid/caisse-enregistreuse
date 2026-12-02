using System.IO;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using MercaPOS.Infrastructure;
using MercaPOS.Licensing.Interfaces;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class DiagnosticsModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly ILicenseStatusProvider _licenseProvider;

    [ObservableProperty] private string _runtimeVersion = RuntimeInformation.FrameworkDescription;
    [ObservableProperty] private string _osDescription = RuntimeInformation.OSDescription;
    [ObservableProperty] private string _machineReference = string.Empty;
    [ObservableProperty] private string _databasePath = string.Empty;
    [ObservableProperty] private string _databaseSizeText = string.Empty;
    [ObservableProperty] private string _licenseStatusText = string.Empty;
    [ObservableProperty] private string _licenseSummary = string.Empty;

    public DiagnosticsModuleViewModel(ILicenseStatusProvider licenseProvider)
    {
        _licenseProvider = licenseProvider;
    }

    public Task InitializeAsync()
    {
        var dbPath = DependencyInjection.GetDefaultDatabasePath();
        DatabasePath = dbPath;
        if (File.Exists(dbPath))
        {
            var kb = new FileInfo(dbPath).Length / 1024.0;
            DatabaseSizeText = $"{kb:N1} Ko (SQLite local opérationnel)";
        }
        else
        {
            DatabaseSizeText = "Base non encore créée sur disque";
        }

        MachineReference = _licenseProvider.GetMachineReference();
        var license = _licenseProvider.GetCurrentStatus();
        LicenseStatusText = $"{license.Edition} — {license.Status}";
        LicenseSummary = license.SummaryMessage;

        return Task.CompletedTask;
    }
}
