using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Customers.Dialogs;

public partial class AddCustomerForm : UserControl
{
    public AddCustomerForm() => InitializeComponent();

    private void NhapLaiSoDienThoai(object sender, System.Windows.RoutedEventArgs e)
    {
        CustomerPhone.Focus();
        CustomerPhone.BringIntoView();
    }

    public void FocusName() => CustomerName.Focus();
}
