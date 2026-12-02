using MercaPOS.Application;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Infrastructure;
using MercaPOS.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MercaPOS.Tests.TestHarness;

public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}

public sealed class MercaPosTestContext : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    public ServiceProvider Services { get; }
    public FakeClock Clock { get; } = new();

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

        services.AddDbContext<MercaPosDbContext>(opt => opt.UseSqlite(connection));
        services.AddMercaPosInfrastructure("Data Source=:memory:");
        services.AddMercaPosApplication();

        // Remplace le DbContext et l'horloge par la connexion mémoire partagée et FakeClock.
        services.AddScoped(_ =>
        {
            var options = new DbContextOptionsBuilder<MercaPosDbContext>()
                .UseSqlite(connection)
                .Options;
            return new MercaPosDbContext(options);
        });
        services.AddSingleton<IClock>(clock);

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
    public INavigationCatalogService Navigation => Services.GetRequiredService<INavigationCatalogService>();
    public ICurrentSessionContext Session => Services.GetRequiredService<ICurrentSessionContext>();
    public MercaPosDbContext Db => Services.GetRequiredService<MercaPosDbContext>();

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
