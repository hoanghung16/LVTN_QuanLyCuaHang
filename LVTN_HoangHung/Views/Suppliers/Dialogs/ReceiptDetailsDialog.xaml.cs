using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Suppliers.Dialogs;

public partial class ReceiptDetailsDialog : UserControl
{
    public ReceiptDetailsDialog() => InitializeComponent();
    public void FocusClose() => CloseButton.Focus();
}
