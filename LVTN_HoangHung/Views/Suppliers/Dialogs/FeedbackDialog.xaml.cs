using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Suppliers.Dialogs;

// Trình bày thông báo, xác nhận và chi tiết phiếu; lệnh xử lý nằm ở ViewModel.
public partial class FeedbackDialog : UserControl
{
    public FeedbackDialog() => InitializeComponent();
    public void FocusConfirm() => DialogConfirm.Focus();
}
