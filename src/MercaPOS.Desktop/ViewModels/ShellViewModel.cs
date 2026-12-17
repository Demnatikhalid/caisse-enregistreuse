using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Desktop.ViewModels.Modules;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MercaPOS.Desktop.ViewModels;

public sealed partial class NavigationItemViewModel : ObservableObject
{
    public NavigationModuleDescriptor Descriptor { get; }

    [ObservableProperty]
    private bool _isSelected;

    public NavigationItemViewModel(NavigationModuleDescriptor descriptor)
    {
        Descriptor = descriptor;
    }

    public string Key => Descriptor.Key;
    public string Title => Descriptor.Title;
    public string Subtitle => Descriptor.Subtitle;
    public string IconKey => Descriptor.IconKey;
    public bool IsImplemented => Descriptor.IsImplementedInCurrentPhase;
}

public partial class ShellViewModel : ObservableObject
{
    private readonly ICurrentSessionContext _sessionContext;
    private readonly INavigationCatalogService _navigationCatalog;
    private readonly IStoreSettingsService _settingsService;
    private readonly IAuthService _authService;
    private readonly IServiceProvider _serviceProvider;
    private readonly Action _onSessionEnded;
    private readonly Action _onSessionLocked;

    public Func<PaymentDialogViewModel, bool>? RequestPaymentDialog { get; set; }
    public Action<Sale, StoreSettings, TicketPaperWidth>? RequestReceiptPreview { get; set; }
    public Action<CashReportSummaryDto, StoreSettings, TicketPaperWidth>? RequestReportPreview { get; set; }

    [ObservableProperty]
    private string _storeName = "MercaPOS";

    [ObservableProperty]
    private string _userFullName = string.Empty;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private UserRole _userRole = UserRole.User;

    [ObservableProperty]
    private string _currentTimeText = DateTime.Now.ToString("HH:mm:ss");

    [ObservableProperty]
    private string _currentDateText = DateTime.Now.ToString("dd/MM/yyyy");

    [ObservableProperty]
    private string _sessionStatusText = "Session active";

    [ObservableProperty]
    private ObservableObject? _activeModuleViewModel;

    [ObservableProperty]
    private NavigationItemViewModel? _selectedNavItem;

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; } = [];

    public ShellViewModel(
        ICurrentSessionContext sessionContext,
        INavigationCatalogService navigationCatalog,
        IStoreSettingsService settingsService,
        IAuthService authService,
        IServiceProvider serviceProvider,
        Action onSessionEnded,
        Action onSessionLocked)
    {
        _sessionContext = sessionContext;
        _navigationCatalog = navigationCatalog;
        _settingsService = settingsService;
        _authService = authService;
        _serviceProvider = serviceProvider;
        _onSessionEnded = onSessionEnded;
        _onSessionLocked = onSessionLocked;
    }

    public async Task LoadForCurrentSessionAsync()
    {
        var user = _sessionContext.CurrentUser;
        if (user is null)
        {
            return;
        }

        var settings = await _settingsService.GetSettingsAsync();
        StoreName = settings.StoreName;
        UserFullName = user.FullName;
        Username = user.Username;
        UserRole = user.Role;
        SessionStatusText = "Session active";
        UpdateClockDisplay();

        NavigationItems.Clear();
        foreach (var descriptor in _navigationCatalog.GetModulesForCurrentUser())
        {
            NavigationItems.Add(new NavigationItemViewModel(descriptor));
        }

        if (NavigationItems.Count > 0)
        {
            await SelectModuleAsync(NavigationItems[0]);
        }
    }

    public void UpdateClockDisplay()
    {
        var now = DateTime.Now;
        CurrentTimeText = now.ToString("HH:mm:ss");
        CurrentDateText = now.ToString("dd/MM/yyyy");
    }

    public Task NavigateToModuleKeyAsync(string moduleKey)
    {
        var target = NavigationItems.FirstOrDefault(n => n.Key == moduleKey);
        return target is not null ? SelectModuleAsync(target) : Task.CompletedTask;
    }

    [RelayCommand]
    private async Task SelectModuleAsync(NavigationItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        foreach (var nav in NavigationItems)
        {
            nav.IsSelected = nav == item;
        }
        SelectedNavItem = item;

        ActiveModuleViewModel = item.Key switch
        {
            "pos.register" => await LoadPosModuleAsync(),
            "pos.held" => await LoadHeldCartsModuleAsync(),
            "pos.history" or "admin.sales" => await LoadSalesHistoryModuleAsync(),
            "pos.xzreports" or "admin.xzreports" => await LoadCashReportsModuleAsync(),
            "admin.products" => await CreateAndLoadAsync<ProductsModuleViewModel>(),
            "admin.employees" => await CreateAndLoadAsync<EmployeesModuleViewModel>(),
            "admin.settings" or "tech.settings" or "tech.setup" => await CreateAndLoadAsync<StoreSettingsModuleViewModel>(),
            "admin.audit" => await CreateAndLoadAsync<AuditLogModuleViewModel>(),
            "session.overview" => await CreateAndLoadAsync<SessionOverviewModuleViewModel>(),
            "tech.diagnostics" or "tech.license" => await CreateAndLoadAsync<DiagnosticsModuleViewModel>(),
            _ => new RoadmapModuleViewModel(item.Descriptor)
        };
    }

    private async Task<PosModuleViewModel> LoadPosModuleAsync()
    {
        var vm = _serviceProvider.GetRequiredService<PosModuleViewModel>();
        vm.RequestPaymentDialog = RequestPaymentDialog;
        vm.RequestReceiptPreview = RequestReceiptPreview;
        vm.RequestNavigateToHeldCarts = () => _ = NavigateToModuleKeyAsync("pos.held");
        await vm.InitializeAsync();
        return vm;
    }

    private async Task<HeldCartsModuleViewModel> LoadHeldCartsModuleAsync()
    {
        var vm = _serviceProvider.GetRequiredService<HeldCartsModuleViewModel>();
        vm.RequestNavigateToPos = () => NavigateToModuleKeyAsync("pos.register");
        await vm.InitializeAsync();
        return vm;
    }

    private async Task<SalesHistoryModuleViewModel> LoadSalesHistoryModuleAsync()
    {
        var vm = _serviceProvider.GetRequiredService<SalesHistoryModuleViewModel>();
        vm.RequestReceiptPreview = RequestReceiptPreview;
        await vm.InitializeAsync();
        return vm;
    }

    private async Task<CashReportsModuleViewModel> LoadCashReportsModuleAsync()
    {
        var vm = _serviceProvider.GetRequiredService<CashReportsModuleViewModel>();
        vm.RequestReportPreview = RequestReportPreview;
        await vm.InitializeAsync();
        return vm;
    }

    private async Task<T> CreateAndLoadAsync<T>() where T : ObservableObject, IAsyncInitializableModule
    {
        var vm = _serviceProvider.GetRequiredService<T>();
        await vm.InitializeAsync();
        return vm;
    }

    [RelayCommand]
    private async Task LockSessionAsync()
    {
        await _authService.LockSessionAsync(SessionEndReason.ManualLock);
        SessionStatusText = "Session verrouillée";
        _onSessionLocked();
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        await _authService.LogoutAsync();
        _onSessionEnded();
    }
}
