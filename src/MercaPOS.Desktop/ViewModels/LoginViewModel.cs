using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.Interfaces;

namespace MercaPOS.Desktop.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IStoreSettingsService _settingsService;
    private readonly Action _onLoginSucceeded;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _storeName = "MercaPOS";

    [ObservableProperty]
    private string _storeSlogan = "Votre commerce, notre priorité.";

    public LoginViewModel(
        IAuthService authService,
        IStoreSettingsService settingsService,
        Action onLoginSucceeded)
    {
        _authService = authService;
        _settingsService = settingsService;
        _onLoginSucceeded = onLoginSucceeded;
    }

    public async Task InitializeAsync()
    {
        var settings = await _settingsService.GetSettingsAsync();
        StoreName = string.IsNullOrWhiteSpace(settings.StoreName) ? "MercaPOS" : settings.StoreName;
        StoreSlogan = string.IsNullOrWhiteSpace(settings.Slogan) ? "Votre commerce, notre priorité." : settings.Slogan;
        ErrorMessage = string.Empty;
        Password = string.Empty;
    }

    [RelayCommand]
    private void TogglePasswordVisibility() => IsPasswordVisible = !IsPasswordVisible;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = string.Empty;
        IsBusy = true;

        try
        {
            var result = await _authService.LoginAsync(Username, Password);
            if (!result.Success)
            {
                ErrorMessage = result.ErrorMessage ?? "Échec de l'authentification.";
                return;
            }

            Password = string.Empty;
            _onLoginSucceeded();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Erreur technique lors de la connexion : {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
