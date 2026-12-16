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

    [Fact]
    public async Task PosViewModel_ScansBarcode_AddsProduct_AndAdminCanCreateProduct()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();
        var mainVm = ctx.MainWindowVm;
        await mainVm.InitializeAsync();

        // Admin crée un nouveau produit
        mainVm.LoginViewModel.Username = "admin";
        mainVm.LoginViewModel.Password = "Admin@2026!";
        await mainVm.LoginViewModel.LoginCommand.ExecuteAsync(null);
        for (var i = 0; i < 30 && mainVm.CurrentViewModel is not ShellViewModel; i++)
        {
            await Task.Delay(50);
        }

        var prodNav = mainVm.ShellViewModel.NavigationItems.First(n => n.Key == "admin.products");
        await mainVm.ShellViewModel.SelectModuleCommand.ExecuteAsync(prodNav);
        var prodVm = Assert.IsType<ProductsModuleViewModel>(mainVm.ShellViewModel.ActiveModuleViewModel);

        prodVm.NewProductCommand.Execute(null);
        prodVm.ProductName = "Eau Ain Saiss 1.5L";
        prodVm.Barcode = "6111035999888";
        prodVm.SalePrice = 6.50m;
        prodVm.StockQuantity = 20m;
        await prodVm.SaveProductCommand.ExecuteAsync(null);
        Assert.Contains(prodVm.Products, p => p.Barcode == "6111035999888");

        // Caissier scanne ce nouveau produit dans la Caisse
        await mainVm.ShellViewModel.LogoutCommand.ExecuteAsync(null);
        for (var i = 0; i < 30 && mainVm.CurrentViewModel is not LoginViewModel; i++)
        {
            await Task.Delay(50);
        }

        mainVm.LoginViewModel.Username = "caissier";
        mainVm.LoginViewModel.Password = "Caissier@2026!";
        await mainVm.LoginViewModel.LoginCommand.ExecuteAsync(null);
        for (var i = 0; i < 30 && mainVm.CurrentViewModel is not ShellViewModel; i++)
        {
            await Task.Delay(50);
        }

        var posVm = Assert.IsType<PosModuleViewModel>(mainVm.ShellViewModel.ActiveModuleViewModel);
        posVm.SearchQuery = "6111035999888";
        await posVm.SubmitScanOrSearchCommand.ExecuteAsync(null);

        Assert.Single(posVm.CartItems);
        Assert.Equal(6.50m, posVm.TotalAmount);

        // Scan d'un produit d'une catégorie supérieure (Informatique, DisplayOrder=5) puis d'une catégorie inférieure (Épicerie, DisplayOrder=2)
        posVm.SearchQuery = "6111035000502"; // Informatique
        await posVm.SubmitScanOrSearchCommand.ExecuteAsync(null);
        posVm.SearchQuery = "6111035000201"; // Épicerie
        await posVm.SubmitScanOrSearchCommand.ExecuteAsync(null);

        Assert.Equal(3, posVm.CartItems.Count);
        Assert.Equal("Boissons", posVm.CartItems[0].CategoryName);
        Assert.Equal("Épicerie", posVm.CartItems[1].CategoryName);
        Assert.Equal("Informatique", posVm.CartItems[2].CategoryName);
    }
}
