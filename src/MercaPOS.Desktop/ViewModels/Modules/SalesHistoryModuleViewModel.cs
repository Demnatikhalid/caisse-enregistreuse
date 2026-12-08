using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class SalesHistoryModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly IPosSaleService _saleService;
    private readonly IStoreSettingsService _settingsService;
    private readonly IPermissionService _permissionService;

    private StoreSettings _settings = new();

    public ObservableCollection<Sale> Sales { get; } = [];

    [ObservableProperty] private string _ticketQuery = string.Empty;
    [ObservableProperty] private Sale? _selectedSale;
    [ObservableProperty] private string _actionReason = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public bool CanCancelSale => _permissionService.HasPermission(PermissionCode.PosCancelSale);
    public bool CanRefundSale => _permissionService.HasPermission(PermissionCode.PosRefund);

    public Action<Sale, StoreSettings, TicketPaperWidth>? RequestReceiptPreview { get; set; }

    public SalesHistoryModuleViewModel(
        IPosSaleService saleService,
        IStoreSettingsService settingsService,
        IPermissionService permissionService)
    {
        _saleService = saleService;
        _settingsService = settingsService;
        _permissionService = permissionService;
    }

    public async Task InitializeAsync()
    {
        _settings = await _settingsService.GetSettingsAsync();
        OnPropertyChanged(nameof(CanCancelSale));
        OnPropertyChanged(nameof(CanRefundSale));
        await RefreshAsync();
    }

    partial void OnTicketQueryChanged(string value) => _ = RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            StatusMessage = string.Empty;
            var list = await _saleService.GetSalesHistoryAsync(TicketQuery);
            var previousId = SelectedSale?.Id;
            Sales.Clear();
            foreach (var sale in list)
            {
                Sales.Add(sale);
            }
            SelectedSale = Sales.FirstOrDefault(s => s.Id == previousId) ?? Sales.FirstOrDefault();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void ReprintSelected()
    {
        if (SelectedSale is null)
        {
            return;
        }

        RequestReceiptPreview?.Invoke(SelectedSale, _settings, TicketPaperWidth.Mm80);
    }

    [RelayCommand]
    private async Task CancelSelectedAsync()
    {
        if (SelectedSale is null)
        {
            return;
        }

        try
        {
            await _saleService.CancelSaleAsync(SelectedSale.Id, ActionReason);
            ActionReason = string.Empty;
            await RefreshAsync();
            StatusMessage = "Vente annulée et stock restauré.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task RefundSelectedAsync()
    {
        if (SelectedSale is null)
        {
            return;
        }

        try
        {
            await _saleService.RefundSaleAsync(SelectedSale.Id, ActionReason);
            ActionReason = string.Empty;
            await RefreshAsync();
            StatusMessage = "Remboursement enregistré et stock restauré.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }
}
