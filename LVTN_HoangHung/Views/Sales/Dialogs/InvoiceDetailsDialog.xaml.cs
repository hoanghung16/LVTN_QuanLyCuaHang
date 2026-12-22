using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Sales.Dialogs;

public partial class InvoiceDetailsDialog : UserControl
{
    public InvoiceDetailsDialog() => InitializeComponent();
    public void FocusClose() => CloseButton.Focus();

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SaleManagementViewModel { ViewedInvoice: { Paid: true } invoice })
            SaleManagementView.PrintInvoice(invoice, this);
    }
}
