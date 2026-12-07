using MercaPOS.Desktop.ViewModels;
using MercaPOS.Desktop.ViewModels.Modules;
using MercaPOS.Tests.TestHarness;

namespace MercaPOS.Tests.Desktop;

public class DesktopViewModelsTests
{
    [Fact]
    public async Task LoginViewModel_LoadsStoreAndLogsInAdmin_AndNavigatesAllModulesWithoutError()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        var mainVm = ctx.MainWindowVm;

        await mainVm.InitializeAsync();
        Assert.Same(mainVm.LoginViewModel, mainVm.CurrentViewModel);
        Assert.Equal("MercaPOS Store", mainVm.LoginViewModel.StoreName);

        mainVm.LoginViewModel.Username = "admin";
        mainVm.LoginViewModel.Password = "Admin@2026!";
        await mainVm.LoginViewModel.LoginCommand.ExecuteAsync(null);

        // Attend le chargement asynchrone de ShellViewModel déclenché par OnLoginSucceeded
        for (var i = 0; i < 30 && mainVm.CurrentViewModel is not ShellViewModel; i++)
        {
            await Task.Delay(50);
        }

        Assert.True(mainVm.IsAuthenticated);
        Assert.Same(mainVm.ShellViewModel, mainVm.CurrentViewModel);
        Assert.NotEmpty(mainVm.ShellViewModel.NavigationItems);

        foreach (var item in mainVm.ShellViewModel.NavigationItems)
        {
            await mainVm.ShellViewModel.SelectModuleCommand.ExecuteAsync(item);
            Assert.NotNull(mainVm.ShellViewModel.ActiveModuleViewModel);
        }

        // Vérifie la concurrence Timer + UserActivity sans crash DbContext
        await Task.WhenAll(mainVm.TickAsync(), mainVm.RegisterUserActivityAsync());

        // Vérifie le verrouillage et déverrouillage
        await mainVm.ShellViewModel.LockSessionCommand.ExecuteAsync(null);
        Assert.True(mainVm.IsLocked);
        mainVm.UnlockPassword = "Admin@2026!";
        await mainVm.UnlockCommand.ExecuteAsync(null);
        Assert.False(mainVm.IsLocked);

        // Vérifie la déconnexion
        await mainVm.ShellViewModel.LogoutCommand.ExecuteAsync(null);
        for (var i = 0; i < 30 && mainVm.CurrentViewModel is not LoginViewModel; i++)
        {
            await Task.Delay(50);
        }
        Assert.False(mainVm.IsAuthenticated);
        Assert.Same(mainVm.LoginViewModel, mainVm.CurrentViewModel);
    }

    [Fact]
    public async Task TechnicianLogin_LoadsDiagnosticsAndSettingsWithoutCrash()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        var mainVm = ctx.MainWindowVm;
        await mainVm.InitializeAsync();

        mainVm.LoginViewModel.Username = "technicien";
        mainVm.LoginViewModel.Password = "Tech@2026!";
        await mainVm.LoginViewModel.LoginCommand.ExecuteAsync(null);

        for (var i = 0; i < 30 && mainVm.CurrentViewModel is not ShellViewModel; i++)
        {
            await Task.Delay(50);
        }

        Assert.True(mainVm.IsAuthenticated);
        var diagNav = mainVm.ShellViewModel.NavigationItems.First(n => n.Key == "tech.diagnostics");
        await mainVm.ShellViewModel.SelectModuleCommand.ExecuteAsync(diagNav);
        var diagVm = Assert.IsType<DiagnosticsModuleViewModel>(mainVm.ShellViewModel.ActiveModuleViewModel);
        Assert.False(string.IsNullOrWhiteSpace(diagVm.RuntimeVersion));
    }
}
