using System.Windows;
using MercaPOS.Application;
using MercaPOS.Desktop.ViewModels;
using MercaPOS.Desktop.ViewModels.Modules;
using MercaPOS.Infrastructure;
using MercaPOS.Infrastructure.Persistence;
using MercaPOS.Licensing.Interfaces;
using MercaPOS.Licensing.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MercaPOS.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        try
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
                await initializer.InitializeAsync(seedDefaultUsers: true);
            }

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Impossible de démarrer MercaPOS :\n{ex.Message}",
                "Erreur de démarrage",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var dbPath = Infrastructure.DependencyInjection.GetDefaultDatabasePath();
        services.AddMercaPosInfrastructure($"Data Source={dbPath}");
        services.AddMercaPosApplication();

        services.AddSingleton<ILicenseStatusProvider, LocalLicenseStatusProvider>();

        services.AddTransient<EmployeesModuleViewModel>();
        services.AddTransient<StoreSettingsModuleViewModel>();
        services.AddTransient<AuditLogModuleViewModel>();
        services.AddTransient<SessionOverviewModuleViewModel>();
        services.AddTransient<DiagnosticsModuleViewModel>();

        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
