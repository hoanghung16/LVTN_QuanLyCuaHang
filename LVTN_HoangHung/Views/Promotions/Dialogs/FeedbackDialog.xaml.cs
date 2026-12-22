using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Promotions.Dialogs;

public partial class FeedbackDialog : UserControl
{
    public FeedbackDialog() => InitializeComponent();
    public void FocusConfirm() => ConfirmButton.Focus();
}
