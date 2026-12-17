using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.Views.Dialogs;

public partial class ReceiptPreviewDialog : Window
{
    private readonly string _jobTitle;
    private readonly Func<TicketPaperWidth, string> _renderContent;
    private TicketPaperWidth _currentWidth;

    public ReceiptPreviewDialog(
        Sale sale,
        StoreSettings settings,
        TicketPaperWidth initialWidth,
        IReceiptFormatter formatter)
        : this($"Ticket {sale.TicketNumber}", initialWidth, w => formatter.FormatTextReceipt(sale, settings, w))
    {
    }

    public ReceiptPreviewDialog(
        CashReportSummaryDto report,
        StoreSettings settings,
        TicketPaperWidth initialWidth,
        IReceiptFormatter formatter)
        : this($"Rapport {report.ReportNumber}", initialWidth, w => formatter.FormatCashReport(report, settings, w))
    {
    }

    private ReceiptPreviewDialog(
        string jobTitle,
        TicketPaperWidth initialWidth,
        Func<TicketPaperWidth, string> renderContent)
    {
        InitializeComponent();
        _jobTitle = jobTitle;
        _currentWidth = initialWidth;
        _renderContent = renderContent;
        Title = $"{jobTitle} — MercaPOS";
        RenderReceipt();
    }

    private void RenderReceipt()
    {
        ReceiptTextBlock.Text = _renderContent(_currentWidth);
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

            var text = _renderContent(_currentWidth);
            var doc = new FlowDocument(new Paragraph(new Run(text)))
            {
                FontFamily = new FontFamily("Consolas, Courier New"),
                FontSize = _currentWidth == TicketPaperWidth.Mm58 ? 9.5 : 10.5,
                PagePadding = new Thickness(8),
                PageWidth = _currentWidth == TicketPaperWidth.Mm58 ? 210 : 290
            };

            IDocumentPaginatorSource paginator = doc;
            dialog.PrintDocument(paginator.DocumentPaginator, _jobTitle);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erreur lors de l'impression :\n{ex.Message}",
                "Erreur d'impression",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
