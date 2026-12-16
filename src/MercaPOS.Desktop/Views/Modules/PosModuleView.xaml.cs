using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MercaPOS.Desktop.ViewModels.Modules;

namespace MercaPOS.Desktop.Views.Modules;

public partial class PosModuleView : UserControl
{
    public PosModuleView()
    {
        InitializeComponent();
        Loaded += (_, _) => ScanSearchBox.Focus();
    }

    private void PosModuleView_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox focusedBox && focusedBox != ScanSearchBox)
        {
            return;
        }

        if (!ScanSearchBox.IsKeyboardFocused && !string.IsNullOrEmpty(e.Text) && !char.IsControl(e.Text[0]))
        {
            ScanSearchBox.Focus();
            ScanSearchBox.CaretIndex = ScanSearchBox.Text.Length;
        }
    }

    private void ScanSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is PosModuleViewModel vm && vm.SubmitScanOrSearchCommand.CanExecute(null))
        {
            vm.SubmitScanOrSearchCommand.Execute(null);
            ScanSearchBox.Focus();
            e.Handled = true;
        }
    }

    private void PosModuleView_KeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not PosModuleViewModel vm)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.F2:
                ScanSearchBox.Focus();
                ScanSearchBox.SelectAll();
                e.Handled = true;
                break;
            case Key.F4 when vm.ToggleManualEntryCommand.CanExecute(null):
                vm.ToggleManualEntryCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F8 when vm.HoldCartCommand.CanExecute(null):
                vm.HoldCartCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F9 when vm.OpenHeldCartsCommand.CanExecute(null):
                vm.OpenHeldCartsCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F12 when vm.OpenPaymentCommand.CanExecute(null):
                vm.OpenPaymentCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
