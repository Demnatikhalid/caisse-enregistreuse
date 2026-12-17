using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Infrastructure.Persistence;
using MercaPOS.Infrastructure.Security;
using MercaPOS.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MercaPOS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMercaPosInfrastructure(
        this IServiceCollection services,
        string sqliteConnectionString)
    {
        services.AddDbContextFactory<MercaPosDbContext>(options =>
            options.UseSqlite(sqliteConnectionString));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IStoreSettingsRepository, StoreSettingsRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IHeldCartRepository, HeldCartRepository>();
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<ICashReportRepository, CashReportRepository>();

        services.AddScoped<DatabaseInitializer>();

        return services;
    }

    public static string GetDefaultDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dataDir = Path.Combine(appData, "MercaPOS", "Data");
        Directory.CreateDirectory(dataDir);
        return Path.Combine(dataDir, "mercapos.db");
    }
}
