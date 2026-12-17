using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using MercaPOS.Application.Interfaces;
using MercaPOS.Desktop.ViewModels;
using MercaPOS.Desktop.Views.Dialogs;

namespace MercaPOS.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IReceiptFormatter _receiptFormatter;
    private readonly DispatcherTimer _timer;

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private const int SwShowNormal = 1;

    public MainWindow(MainWindowViewModel viewModel, IReceiptFormatter receiptFormatter)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _receiptFormatter = receiptFormatter;
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;

        _viewModel.ShellViewModel.RequestPaymentDialog = paymentVm =>
        {
            var dialog = new PaymentDialog(paymentVm) { Owner = this };
            return dialog.ShowDialog() == true;
        };

        _viewModel.ShellViewModel.RequestReceiptPreview = (sale, settings, width) =>
        {
            var preview = new ReceiptPreviewDialog(sale, settings, width, _receiptFormatter) { Owner = this };
            preview.ShowDialog();
        };

        _viewModel.ShellViewModel.RequestReportPreview = (report, settings, width) =>
        {
            var preview = new ReceiptPreviewDialog(report, settings, width, _receiptFormatter) { Owner = this };
            preview.ShowDialog();
        };

        AdaptToWorkArea();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += async (_, _) => await _viewModel.TickAsync();
        Loaded += async (_, _) =>
        {
            EnsureVisibleForeground();
            await _viewModel.InitializeAsync();
            _timer.Start();
        };
        Closed += (_, _) => _timer.Stop();
    }

    private void AdaptToWorkArea()
    {
        var workArea = SystemParameters.WorkArea;
        if (workArea.Width > 0 && workArea.Height > 0)
        {
            Width = Math.Min(1280, Math.Max(MinWidth, workArea.Width * 0.9));
            Height = Math.Min(800, Math.Max(MinHeight, workArea.Height * 0.9));
            Left = workArea.Left + Math.Max(0, (workArea.Width - Width) / 2);
            Top = workArea.Top + Math.Max(0, (workArea.Height - Height) / 2);
        }
    }

    public void EnsureVisibleForeground()
    {
        ShowInTaskbar = true;
        Visibility = Visibility.Visible;
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            ShowWindow(hwnd, SwShowNormal);
            SetForegroundWindow(hwnd);
        }

        Topmost = true;
        Activate();
        Topmost = false;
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
