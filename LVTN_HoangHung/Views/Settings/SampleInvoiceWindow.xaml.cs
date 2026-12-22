using LVTN_HoangHung.Configuration;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Views.Settings;

public partial class SampleInvoiceWindow : Window
{
    private readonly StoreSettings settings;
    private readonly SaleInvoiceItem invoice = InvoiceDocumentBuilder.CreateSample();

    public SampleInvoiceWindow(StoreSettings settings)
    {
        InitializeComponent();
        this.settings = settings;
        InvoiceViewer.Document = InvoiceDocumentBuilder.Create(invoice, settings, sample: true);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
                return;
            var document = InvoiceDocumentBuilder.Create(invoice, settings, true, dialog.PrintableAreaWidth, dialog.PrintableAreaHeight);
            dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, "Hóa đơn mẫu");
        }
        catch (Exception)
        {
            MessageBox.Show(this, "Không in được hóa đơn mẫu. Hãy kiểm tra máy in và thử lại.", "In hóa đơn mẫu", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
