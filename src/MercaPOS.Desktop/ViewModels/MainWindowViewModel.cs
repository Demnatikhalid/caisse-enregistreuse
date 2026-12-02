using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Desktop.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly ICurrentSessionContext _sessionContext;

    public LoginViewModel LoginViewModel { get; }
    public ShellViewModel ShellViewModel { get; }

    [ObservableProperty]
    private ObservableObject? _currentViewModel;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private bool _isLocked;

    [ObservableProperty]
    private string _lockedUsername = string.Empty;

    [ObservableProperty]
    private string _unlockPassword = string.Empty;

    [ObservableProperty]
    private string _unlockErrorMessage = string.Empty;

    public MainWindowViewModel(
        IAuthService authService,
        ICurrentSessionContext sessionContext,
        IStoreSettingsService settingsService,
        INavigationCatalogService navigationCatalog,
        IServiceProvider serviceProvider)
    {
        _authService = authService;
        _sessionContext = sessionContext;

        LoginViewModel = new LoginViewModel(authService, settingsService, OnLoginSucceeded);
        ShellViewModel = new ShellViewModel(
            sessionContext,
            navigationCatalog,
            settingsService,
            authService,
            serviceProvider,
            OnSessionEnded,
            OnSessionLocked);

        CurrentViewModel = LoginViewModel;
    }

    public async Task InitializeAsync()
    {
        await LoginViewModel.InitializeAsync();
        CurrentViewModel = LoginViewModel;
    }

    public async Task TickAsync()
    {
        if (IsAuthenticated)
        {
            ShellViewModel.UpdateClockDisplay();
            if (!IsLocked)
            {
                var timedOut = await _authService.CheckAndEnforceInactivityTimeoutAsync();
                if (timedOut)
                {
                    OnSessionLocked();
                }
            }
        }
    }

    public Task RegisterUserActivityAsync() =>
        IsAuthenticated && !IsLocked
            ? _authService.TouchActivityAsync()
            : Task.CompletedTask;

    private async void OnLoginSucceeded()
    {
        IsAuthenticated = true;
        IsLocked = false;
        UnlockPassword = string.Empty;
        UnlockErrorMessage = string.Empty;
        await ShellViewModel.LoadForCurrentSessionAsync();
        CurrentViewModel = ShellViewModel;
    }

    private void OnSessionLocked()
    {
        IsLocked = true;
        LockedUsername = _sessionContext.CurrentUser?.FullName ?? _sessionContext.CurrentUser?.Username ?? "Session";
        UnlockPassword = string.Empty;
        UnlockErrorMessage = string.Empty;
    }

    private async void OnSessionEnded()
    {
        IsAuthenticated = false;
        IsLocked = false;
        UnlockPassword = string.Empty;
        UnlockErrorMessage = string.Empty;
        await LoginViewModel.InitializeAsync();
        CurrentViewModel = LoginViewModel;
    }

    [RelayCommand]
    private async Task UnlockAsync()
    {
        UnlockErrorMessage = string.Empty;
        var unlocked = await _authService.UnlockSessionAsync(UnlockPassword);
        if (!unlocked)
        {
            UnlockErrorMessage = "Mot de passe incorrect.";
            return;
        }

        UnlockPassword = string.Empty;
        IsLocked = false;
        ShellViewModel.SessionStatusText = "Session active";
    }

    [RelayCommand]
    private async Task SwitchAccountAsync()
    {
        await _authService.LogoutAsync();
        OnSessionEnded();
    }
}
