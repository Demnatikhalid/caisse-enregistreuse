using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.Views.Dialogs;

public partial class ReceiptPreviewDialog : Window
{
    private readonly Sale _sale;
    private readonly StoreSettings _settings;
    private readonly IReceiptFormatter _formatter;
    private TicketPaperWidth _currentWidth;

    public ReceiptPreviewDialog(
        Sale sale,
        StoreSettings settings,
        TicketPaperWidth initialWidth,
        IReceiptFormatter formatter)
    {
        InitializeComponent();
        _sale = sale;
        _settings = settings;
        _currentWidth = initialWidth;
        _formatter = formatter;
        RenderReceipt();
    }

    private void RenderReceipt()
    {
        ReceiptTextBlock.Text = _formatter.FormatTextReceipt(_sale, _settings, _currentWidth);
        ReceiptTextBlock.FontSize = _currentWidth == TicketPaperWidth.Mm58 ? 11.5 : 12.5;
    }

    private void Btn58_Click(object sender, RoutedEventArgs e)
    {
        _currentWidth = TicketPaperWidth.Mm58;
        RenderReceipt();
    }

    private void Btn80_Click(object sender, RoutedEventArgs e)
    {
        _currentWidth = TicketPaperWidth.Mm80;
        RenderReceipt();
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            var text = _formatter.FormatTextReceipt(_sale, _settings, _currentWidth);
            var doc = new FlowDocument(new Paragraph(new Run(text)))
            {
                FontFamily = new FontFamily("Consolas, Courier New"),
                FontSize = _currentWidth == TicketPaperWidth.Mm58 ? 9.5 : 10.5,
                PagePadding = new Thickness(8),
                PageWidth = _currentWidth == TicketPaperWidth.Mm58 ? 210 : 290
            };

            IDocumentPaginatorSource paginator = doc;
            dialog.PrintDocument(paginator.DocumentPaginator, $"Ticket {_sale.TicketNumber}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erreur lors de l'impression du ticket :\n{ex.Message}",
                "Erreur d'impression",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
