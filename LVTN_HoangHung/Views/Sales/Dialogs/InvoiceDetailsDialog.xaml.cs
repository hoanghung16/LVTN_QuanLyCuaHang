using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Sales.Dialogs;

public partial class InvoiceDetailsDialog : UserControl
{
    public InvoiceDetailsDialog() => InitializeComponent();
    public void FocusClose()
    {
        if (BackToInvoice.IsVisible) BackToInvoice.Focus();
        else CloseButton.Focus();
    }

    private async void XuLyInHoaDon(object sender, RoutedEventArgs e)
    {
        if (DataContext is SaleManagementViewModel { ViewedInvoice: { CanPrint: true } invoice })
            await SaleManagementView.InHoaDonAsync(invoice, this);
    }
}
