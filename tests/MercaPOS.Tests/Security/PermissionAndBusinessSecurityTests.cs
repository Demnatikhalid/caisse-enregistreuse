using MercaPOS.Application.DTOs;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Tests.TestHarness;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Tests.Security;

public class PermissionAndBusinessSecurityTests
{
    [Fact]
    public async Task Cashier_CannotInvokeAdminOrTechnicianBusinessServices_AndAttemptsAreAudited()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        Assert.True(ctx.Permissions.HasPermission(PermissionCode.PosSell));
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.PosModifyPrice));
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.EmployeesManage));
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.LicenseActivate));

        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.Users.CreateUserAsync(new CreateUserRequest("Hack", "hacker", "Pass@123", UserRole.Admin)));

        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.Audit.GetRecentLogsAsync());

        var settings = await ctx.Settings.GetSettingsAsync();
        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.Settings.UpdateSettingsAsync(settings));

        var deniedCount = await ctx.Db.AuditLogs.CountAsync(a => a.Outcome == AuditOutcome.Denied);
        Assert.True(deniedCount >= 3);
    }

    [Fact]
    public async Task Admin_CanCreateCashierAndCustomizePermissions_ButCannotGrantTechnicianInstallPermission()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        await ctx.Auth.LoginAsync("admin", "Admin@2026!");

        var created = await ctx.Users.CreateUserAsync(new CreateUserRequest(
            "Youssef El Amrani",
            "youssef",
            "Youssef@2026!",
            UserRole.User));

        await ctx.Permissions.SetUserPermissionOverrideAsync(created.Id, PermissionCode.PosDiscount, true);
        var effective = await ctx.Permissions.GetEffectivePermissionsAsync(created.Id);
        Assert.Contains(PermissionCode.PosDiscount, effective);

        // Interdiction d'attribuer des permissions techniques d'installation/licence serveur
        await Assert.ThrowsAsync<UnauthorizedOperationException>(() =>
            ctx.Permissions.SetUserPermissionOverrideAsync(created.Id, PermissionCode.LicenseActivate, true));

        // Le nouveau caissier hérite de sa permission personnalisée à la connexion
        await ctx.Auth.LogoutAsync();
        var cashierLogin = await ctx.Auth.LoginAsync("youssef", "Youssef@2026!");
        Assert.True(cashierLogin.Success);
        Assert.True(ctx.Permissions.HasPermission(PermissionCode.PosDiscount));
    }

    [Fact]
    public async Task Admin_CanUpdateStoreSettings_AndTechnicianHasScopedModulesOnly()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();

        await ctx.Auth.LoginAsync("admin", "Admin@2026!");
        var settings = await ctx.Settings.GetSettingsAsync();
        Assert.Equal("MAD", settings.CurrencyCode);
        Assert.Equal("DH", settings.CurrencySymbol);

        settings.StoreName = "Hanout Al Baraka";
        settings.IsVatEnabled = true;
        settings.DefaultVatRate = 10.00m;
        await ctx.Settings.UpdateSettingsAsync(settings);

        var reloaded = await ctx.Settings.GetSettingsAsync();
        Assert.Equal("Hanout Al Baraka", reloaded.StoreName);
        Assert.True(reloaded.IsVatEnabled);
        Assert.Equal(10.00m, reloaded.DefaultVatRate);

        var adminModules = ctx.Navigation.GetModulesForCurrentUser().Select(m => m.Key).ToList();
        Assert.Contains("admin.dashboard", adminModules);
        Assert.Contains("admin.employees", adminModules);
        Assert.DoesNotContain("tech.license", adminModules);

        // Connexion Technicien : pas d'accès Dashboard financier ni employés ni caisse
        await ctx.Auth.LogoutAsync();
        await ctx.Auth.LoginAsync("technicien", "Tech@2026!");
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.DashboardView));
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.ReportsView));
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.EmployeesManage));
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.PosSell));
        Assert.True(ctx.Permissions.HasPermission(PermissionCode.DiagnosticsView));

        var techModules = ctx.Navigation.GetModulesForCurrentUser().Select(m => m.Key).ToList();
        Assert.Contains("tech.diagnostics", techModules);
        Assert.Contains("tech.license", techModules);
        Assert.DoesNotContain("admin.dashboard", techModules);
    }
}
