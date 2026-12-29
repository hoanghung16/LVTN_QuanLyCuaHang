using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Sales.Dialogs;

public partial class SaleFeedbackDialog : UserControl
{
    public SaleFeedbackDialog() => InitializeComponent();

    public void FocusConfirm()
    {
        if (PaymentMethod.IsVisible) PaymentMethod.Focus();
        else ConfirmButton.Focus();
    }
}
