using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MercaPOS.Desktop.ViewModels;

namespace MercaPOS.Desktop.Views;

public partial class LoginView : UserControl
{
    private bool _syncing;

    public LoginView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => UsernameBox.Focus();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is LoginViewModel oldVm)
        {
            oldVm.PropertyChanged -= ViewModel_PropertyChanged;
        }

        if (e.NewValue is LoginViewModel newVm)
        {
            newVm.PropertyChanged += ViewModel_PropertyChanged;
            SyncPasswordBoxFromViewModel(newVm.Password);
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LoginViewModel.Password) && DataContext is LoginViewModel vm)
        {
            SyncPasswordBoxFromViewModel(vm.Password);
        }
    }

    private void SyncPasswordBoxFromViewModel(string password)
    {
        if (_syncing || HiddenPasswordBox.Password == password)
        {
            return;
        }

        _syncing = true;
        HiddenPasswordBox.Password = password;
        _syncing = false;
    }

    private void HiddenPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncing || DataContext is not LoginViewModel vm)
        {
            return;
        }

        _syncing = true;
        vm.Password = HiddenPasswordBox.Password;
        _syncing = false;
    }

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is LoginViewModel vm && vm.LoginCommand.CanExecute(null))
        {
            vm.LoginCommand.Execute(null);
        }
    }
}
