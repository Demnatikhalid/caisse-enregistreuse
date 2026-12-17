using MercaPOS.Application;
using MercaPOS.Application.Interfaces;
using MercaPOS.Desktop.ViewModels;
using MercaPOS.Desktop.ViewModels.Modules;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Infrastructure;
using MercaPOS.Infrastructure.Persistence;
using MercaPOS.Licensing.Interfaces;
using MercaPOS.Licensing.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MercaPOS.Tests.TestHarness;

public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}

internal sealed class SharedConnectionDbContextFactory : IDbContextFactory<MercaPosDbContext>
{
    private readonly DbContextOptions<MercaPosDbContext> _options;

    public SharedConnectionDbContextFactory(SqliteConnection connection)
    {
        _options = new DbContextOptionsBuilder<MercaPosDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    public MercaPosDbContext CreateDbContext() => new(_options);
}

public sealed class MercaPosTestContext : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    public ServiceProvider Services { get; }
    public FakeClock Clock { get; }

    private MercaPosTestContext(SqliteConnection connection, ServiceProvider services, FakeClock clock)
    {
        _connection = connection;
        Services = services;
        Clock = clock;
    }

    public static async Task<MercaPosTestContext> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var clock = new FakeClock();
        var services = new ServiceCollection();

        services.AddMercaPosInfrastructure("Data Source=:memory:");
        services.AddMercaPosApplication();

        var factory = new SharedConnectionDbContextFactory(connection);
        services.AddSingleton<IDbContextFactory<MercaPosDbContext>>(factory);
        services.AddScoped(_ => factory.CreateDbContext());
        services.AddSingleton<IClock>(clock);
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

        var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
            await initializer.InitializeAsync(seedDefaultUsers: true);
        }

        return new MercaPosTestContext(connection, provider, clock);
    }

    public IAuthService Auth => Services.GetRequiredService<IAuthService>();
    public IPermissionService Permissions => Services.GetRequiredService<IPermissionService>();
    public IUserManagementService Users => Services.GetRequiredService<IUserManagementService>();
    public IStoreSettingsService Settings => Services.GetRequiredService<IStoreSettingsService>();
    public IAuditService Audit => Services.GetRequiredService<IAuditService>();
    public ICatalogService Catalog => Services.GetRequiredService<ICatalogService>();
    public IPosSaleService PosSale => Services.GetRequiredService<IPosSaleService>();
    public ICashReportService CashReports => Services.GetRequiredService<ICashReportService>();
    public IReceiptFormatter ReceiptFormatter => Services.GetRequiredService<IReceiptFormatter>();
    public INavigationCatalogService Navigation => Services.GetRequiredService<INavigationCatalogService>();
    public ICurrentSessionContext Session => Services.GetRequiredService<ICurrentSessionContext>();
    public MainWindowViewModel MainWindowVm => Services.GetRequiredService<MainWindowViewModel>();
    public MercaPosDbContext Db => Services.GetRequiredService<IDbContextFactory<MercaPosDbContext>>().CreateDbContext();

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
