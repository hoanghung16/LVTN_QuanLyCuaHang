using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Customers.Dialogs;

public partial class InvoiceDetailsDialog : UserControl
{
    public InvoiceDetailsDialog() => InitializeComponent();
    public void FocusClose() => CloseButton.Focus();
}
