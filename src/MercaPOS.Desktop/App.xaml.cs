using System.IO;
using System.Windows;
using System.Windows.Threading;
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

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            LogInfo("Démarrage de MercaPOS.Desktop...");
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            using (var scope = _serviceProvider.CreateScope())
            {
                var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
                await initializer.InitializeAsync(seedDefaultUsers: true);
            }
            LogInfo("Base SQLite initialisée.");

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();
            mainWindow.EnsureVisibleForeground();
            LogInfo($"MainWindow affichée ({mainWindow.Width:0}x{mainWindow.Height:0} @ {mainWindow.Left:0},{mainWindow.Top:0}, Visible={mainWindow.IsVisible}, State={mainWindow.WindowState}).");
        }
        catch (Exception ex)
        {
            LogError("Erreur fatale OnStartup", ex);
            MessageBox.Show(
                $"Impossible de démarrer MercaPOS :\n{ex.Message}",
                "Erreur de démarrage",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogError("DispatcherUnhandledException", e.Exception);
        MessageBox.Show(
            $"Erreur inattendue :\n{e.Exception.Message}",
            "Erreur MercaPOS",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogError("UnhandledException", ex);
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var dbPath = Infrastructure.DependencyInjection.GetDefaultDatabasePath();
        services.AddMercaPosInfrastructure($"Data Source={dbPath}");
        services.AddMercaPosApplication();

        services.AddSingleton<ILicenseStatusProvider, LocalLicenseStatusProvider>();

        services.AddTransient<PosModuleViewModel>();
        services.AddTransient<HeldCartsModuleViewModel>();
        services.AddTransient<SalesHistoryModuleViewModel>();
        services.AddTransient<CashReportsModuleViewModel>();
        services.AddTransient<ProductsModuleViewModel>();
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
        LogInfo($"Fermeture de MercaPOS.Desktop (code {e.ApplicationExitCode}).");
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void LogInfo(string message) => WriteLog("INFO", message);
    private static void LogError(string context, Exception ex) => WriteLog("ERROR", $"{context}: {ex}");

    private static void WriteLog(string level, string message)
    {
        try
        {
            var logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MercaPOS",
                "logs");
            Directory.CreateDirectory(logDir);
            var logFile = Path.Combine(logDir, "app.log");
            File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Ignore logging failures
        }
    }
}
