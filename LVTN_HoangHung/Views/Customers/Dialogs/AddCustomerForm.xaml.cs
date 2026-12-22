using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Customers.Dialogs;

public partial class AddCustomerForm : UserControl
{
    public AddCustomerForm() => InitializeComponent();
    public void FocusName() => CustomerName.Focus();
}
