using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Customers.Dialogs;

public partial class FeedbackDialog : UserControl
{
    public FeedbackDialog() => InitializeComponent();
    public void FocusConfirm() => ConfirmButton.Focus();
}
