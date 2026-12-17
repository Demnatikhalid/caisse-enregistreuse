using MercaPOS.Application.Interfaces;
using MercaPOS.Application.Services;
using MercaPOS.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MercaPOS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMercaPosApplication(this IServiceCollection services)
    {
        services.AddSingleton<ICurrentSessionContext, CurrentSessionContext>();
        services.AddSingleton<IPendingCartResumeBuffer, PendingCartResumeBuffer>();
        services.AddSingleton<IReceiptFormatter, ReceiptFormatter>();

        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IStoreSettingsService, StoreSettingsService>();
        services.AddScoped<INavigationCatalogService, NavigationCatalogService>();

        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IPosSaleService, PosSaleService>();
        services.AddScoped<ICashReportService, CashReportService>();

        return services;
    }
}
