using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Suppliers.Dialogs;

public partial class AddSupplierForm : UserControl
{
    public AddSupplierForm() => InitializeComponent();

    public void FocusName()
    {
        SupplierName.Focus();
        SupplierName.SelectAll();
    }
}
