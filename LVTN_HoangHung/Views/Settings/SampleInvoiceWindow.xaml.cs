using LVTN_HoangHung.Configuration;
using System.Windows;
using System.Windows.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Views.Settings;

public partial class SampleInvoiceWindow : Window
{
    private readonly StoreSettings settings;
    private readonly SaleInvoiceItem invoice = InvoiceDocumentBuilder.TaoHoaDonMau();

    public SampleInvoiceWindow(StoreSettings settings)
    {
        InitializeComponent();
        this.settings = settings;
        InvoiceViewer.Document = InvoiceDocumentBuilder.TaoBanInHoaDon(invoice, settings, sample: true);
        InvoiceViewer.CommandBindings.Add(new CommandBinding(ApplicationCommands.Print, (sender, args) =>
        {
            args.Handled = true;
            InHoaDonMau(sender, args);
        }));
    }

    private void DongHoaDonMau(object sender, RoutedEventArgs e) => Close();

    private async void InHoaDonMau(object sender, RoutedEventArgs e)
    {
        if (!PrintButton.IsEnabled) return;
        PrintButton.IsEnabled = false;
        PrintButton.Content = "Đang xử lý…";
        try
        {
            await InvoicePrinter.InHoaDonAsync(this, "HoaDon-Mau", (width, height) =>
                InvoiceDocumentBuilder.TaoBanInHoaDon(invoice, settings, true, width, height));
        }
        finally
        {
            PrintButton.Content = "In hóa đơn mẫu";
            PrintButton.IsEnabled = true;
        }
    }
}
