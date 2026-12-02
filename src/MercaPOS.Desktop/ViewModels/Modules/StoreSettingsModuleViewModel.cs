using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class StoreSettingsModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly IStoreSettingsService _settingsService;
    private Guid _settingsId;

    public IReadOnlyList<BusinessSector> Sectors { get; } = Enum.GetValues<BusinessSector>();

    [ObservableProperty] private string _storeName = string.Empty;
    [ObservableProperty] private string _slogan = string.Empty;
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _legalInfo = string.Empty;
    [ObservableProperty] private string _country = "Maroc";
    [ObservableProperty] private string _currencyCode = "MAD";
    [ObservableProperty] private string _currencySymbol = "DH";
    [ObservableProperty] private string _language = "fr-MA";
    [ObservableProperty] private string _dateFormat = "dd/MM/yyyy";
    [ObservableProperty] private bool _isVatEnabled;
    [ObservableProperty] private decimal _defaultVatRate = 20m;
    [ObservableProperty] private BusinessSector _sector = BusinessSector.GeneralRetail;
    [ObservableProperty] private int _inactivityTimeoutMinutes = 15;
    [ObservableProperty] private int _maxFailedLoginAttempts = 5;
    [ObservableProperty] private int _lockoutMinutes = 10;

    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isError;

    public StoreSettingsModuleViewModel(IStoreSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public async Task InitializeAsync()
    {
        var current = await _settingsService.GetSettingsAsync();
        _settingsId = current.Id;
        StoreName = current.StoreName;
        Slogan = current.Slogan;
        Address = current.Address;
        Phone = current.Phone;
        LegalInfo = current.LegalInfo;
        Country = current.Country;
        CurrencyCode = current.CurrencyCode;
        CurrencySymbol = current.CurrencySymbol;
        Language = current.Language;
        DateFormat = current.DateFormat;
        IsVatEnabled = current.IsVatEnabled;
        DefaultVatRate = current.DefaultVatRate;
        Sector = current.Sector;
        InactivityTimeoutMinutes = current.InactivityTimeoutMinutes;
        MaxFailedLoginAttempts = current.MaxFailedLoginAttempts;
        LockoutMinutes = current.LockoutMinutes;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            await _settingsService.UpdateSettingsAsync(new StoreSettings
            {
                Id = _settingsId,
                StoreName = StoreName,
                Slogan = Slogan,
                Address = Address,
                Phone = Phone,
                LegalInfo = LegalInfo,
                Country = Country,
                CurrencyCode = CurrencyCode,
                CurrencySymbol = CurrencySymbol,
                Language = Language,
                DateFormat = DateFormat,
                IsVatEnabled = IsVatEnabled,
                DefaultVatRate = DefaultVatRate,
                Sector = Sector,
                InactivityTimeoutMinutes = InactivityTimeoutMinutes,
                MaxFailedLoginAttempts = MaxFailedLoginAttempts,
                LockoutMinutes = LockoutMinutes
            });

            IsError = false;
            StatusMessage = "Paramètres enregistrés et journalisés avec succès.";
        }
        catch (Exception ex)
        {
            IsError = true;
            StatusMessage = ex.Message;
        }
    }
}
