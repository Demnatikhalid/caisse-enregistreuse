using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Services;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class CashReportsModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly ICashReportService _reportService;
    private readonly IStoreSettingsService _settingsService;
    private readonly IPermissionService _permissionService;

    private StoreSettings _settings = new();

    public ObservableCollection<CashClosureReport> ZHistory { get; } = [];

    [ObservableProperty] private CashReportSummaryDto? _currentReport;
    [ObservableProperty] private CashClosureReport? _selectedZReport;
    [ObservableProperty] private decimal _openingFloat;
    [ObservableProperty] private decimal _declaredCash;
    [ObservableProperty] private string _closureNotes = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _currencySymbol = "DH";

    public bool CanCloseZReport =>
        _permissionService.HasPermission(PermissionCode.ReportsView) ||
        _permissionService.HasPermission(PermissionCode.PosViewAllHistory);

    public decimal LiveCashDifference => CurrentReport is null
        ? 0m
        : PosPriceCalculator.RoundMoney(DeclaredCash - (OpeningFloat + CurrentReport.CashTotal));

    public Action<CashReportSummaryDto, StoreSettings, TicketPaperWidth>? RequestReportPreview { get; set; }

    public CashReportsModuleViewModel(
        ICashReportService reportService,
        IStoreSettingsService settingsService,
        IPermissionService permissionService)
    {
        _reportService = reportService;
        _settingsService = settingsService;
        _permissionService = permissionService;
    }

    public async Task InitializeAsync()
    {
        _settings = await _settingsService.GetSettingsAsync();
        CurrencySymbol = string.IsNullOrWhiteSpace(_settings.CurrencySymbol) ? "DH" : _settings.CurrencySymbol;
        OnPropertyChanged(nameof(CanCloseZReport));
        await GenerateXReportAsync();
        if (CanCloseZReport)
        {
            await RefreshZHistoryAsync();
        }
    }

    partial void OnOpeningFloatChanged(decimal value) => OnPropertyChanged(nameof(LiveCashDifference));
    partial void OnDeclaredCashChanged(decimal value) => OnPropertyChanged(nameof(LiveCashDifference));

    [RelayCommand]
    private async Task GenerateXReportAsync()
    {
        try
        {
            StatusMessage = string.Empty;
            CurrentReport = await _reportService.GenerateXReportAsync(OpeningFloat);
            DeclaredCash = CurrentReport.ExpectedCashInDrawer;
            OnPropertyChanged(nameof(LiveCashDifference));
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task CloseZReportAsync()
    {
        try
        {
            var closed = await _reportService.CloseZReportAsync(new CloseZReportRequest(OpeningFloat, DeclaredCash, ClosureNotes));
            CurrentReport = closed;
            ClosureNotes = string.Empty;
            await RefreshZHistoryAsync();
            StatusMessage = $"Clôture Z '{closed.ReportNumber}' enregistrée (Écart : {closed.CashDifference:0.00} {CurrencySymbol}).";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task RefreshZHistoryAsync()
    {
        if (!CanCloseZReport)
        {
            return;
        }

        try
        {
            var list = await _reportService.GetZReportHistoryAsync();
            ZHistory.Clear();
            foreach (var r in list)
            {
                ZHistory.Add(r);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void PreviewCurrentReport()
    {
        if (CurrentReport is null)
        {
            return;
        }
        RequestReportPreview?.Invoke(CurrentReport, _settings, TicketPaperWidth.Mm80);
    }

    [RelayCommand]
    private void PreviewSelectedZReport()
    {
        if (SelectedZReport is null)
        {
            return;
        }

        var dto = new CashReportSummaryDto(
            IsZReport: true,
            ReportNumber: SelectedZReport.ReportNumber,
            PeriodStartUtc: SelectedZReport.PeriodStartUtc,
            PeriodEndUtc: SelectedZReport.PeriodEndUtc,
            GeneratedAtUtc: SelectedZReport.ClosedAtUtc,
            GeneratedBy: SelectedZReport.ClosedByUsername,
            SalesCount: SelectedZReport.SalesCount,
            CancelledCount: SelectedZReport.CancelledCount,
            RefundedCount: SelectedZReport.RefundedCount,
            GrossSalesTotal: SelectedZReport.GrossSalesTotal,
            TotalDiscount: SelectedZReport.TotalDiscount,
            TotalTax: SelectedZReport.TotalTax,
            NetSalesTotal: SelectedZReport.NetSalesTotal,
            CashTotal: SelectedZReport.CashTotal,
            CardTotal: SelectedZReport.CardTotal,
            OtherTotal: SelectedZReport.OtherTotal,
            OpeningFloat: SelectedZReport.OpeningFloat,
            ExpectedCashInDrawer: PosPriceCalculator.RoundMoney(SelectedZReport.OpeningFloat + SelectedZReport.CashTotal),
            DeclaredCash: SelectedZReport.DeclaredCash,
            CashDifference: SelectedZReport.CashDifference,
            Notes: SelectedZReport.Notes);

        RequestReportPreview?.Invoke(dto, _settings, TicketPaperWidth.Mm80);
    }
}
