using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Warranties;

public partial class WarrantyEditor : UserControl
{
    public WarrantyEditor() => InitializeComponent();

    public void FocusSerial() => SerialBox.Focus();

    public void LuuPhieuHienTai()
    {
        if (DataContext is not WarrantyManagementViewModel vm)
            return;
        if (CoLoiNhapLieu(this))
        {
            vm.Notice = "Hãy kiểm tra các ô được đánh dấu đỏ.";
            return;
        }
        vm.LuuCommand.Execute(null);
    }

    // Lỗi gõ ngày nằm trong control WPF; không ghi lại giá trị ngày cũ khi parse thất bại.
    public static bool CoLoiNhapLieu(DependencyObject root)
    {
        if (root is UIElement element && element.IsVisible && element.IsEnabled && System.Windows.Controls.Validation.GetHasError(root))
            return true;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (CoLoiNhapLieu(VisualTreeHelper.GetChild(root, i)))
                return true;
        return false;
    }
}
