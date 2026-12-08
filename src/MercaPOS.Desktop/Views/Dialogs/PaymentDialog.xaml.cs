using System.Windows;
using MercaPOS.Desktop.ViewModels.Modules;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.Views.Dialogs;

public partial class PaymentDialog : Window
{
    private readonly PaymentDialogViewModel _viewModel;

    public PaymentDialog(PaymentDialogViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += (_, _) =>
        {
            CashInputBox.Focus();
            CashInputBox.SelectAll();
        };
    }

    private void MethodCash_Click(object sender, RoutedEventArgs e) => _viewModel.SelectedMethod = PaymentMethod.Cash;
    private void MethodCard_Click(object sender, RoutedEventArgs e) => _viewModel.SelectedMethod = PaymentMethod.Card;
    private void MethodMixed_Click(object sender, RoutedEventArgs e) => _viewModel.SelectedMethod = PaymentMethod.Mixed;
    private void MethodOther_Click(object sender, RoutedEventArgs e) => _viewModel.SelectedMethod = PaymentMethod.Other;

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.BuildValidatedPayments() is not null)
        {
            DialogResult = true;
            Close();
        }
    }
}
