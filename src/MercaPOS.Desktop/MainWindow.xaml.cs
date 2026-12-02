using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using MercaPOS.Desktop.ViewModels;

namespace MercaPOS.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly DispatcherTimer _timer;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += async (_, _) => await _viewModel.TickAsync();
        Loaded += async (_, _) =>
        {
            await _viewModel.InitializeAsync();
            _timer.Start();
        };
        Closed += (_, _) => _timer.Stop();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsLocked) && _viewModel.IsLocked)
        {
            UnlockPasswordBox.Password = string.Empty;
            UnlockPasswordBox.Focus();
        }
    }

    private async void Window_UserActivity(object sender, InputEventArgs e)
    {
        await _viewModel.RegisterUserActivityAsync();
    }

    private void UnlockPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.UnlockPassword = UnlockPasswordBox.Password;
    }

    private void UnlockPasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _viewModel.UnlockCommand.CanExecute(null))
        {
            _viewModel.UnlockCommand.Execute(null);
        }
    }
}
