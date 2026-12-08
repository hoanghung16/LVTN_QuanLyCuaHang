using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Warranties;

public partial class WarrantyEditor : UserControl
{
    public WarrantyEditor() => InitializeComponent();
    private void Save_Click(object sender, RoutedEventArgs e)
        => SaveCurrent();

    public void FocusSerial() => SerialBox.Focus();

    public void SaveCurrent()
    {
        if (DataContext is not WarrantyManagementViewModel vm) return;
        if (HasInputError(this)) { vm.Notice = "Hãy kiểm tra các ô được đánh dấu đỏ."; return; }
        vm.SaveCommand.Execute(null);
    }

    // Lỗi gõ ngày nằm trong control WPF; không ghi lại giá trị ngày cũ khi parse thất bại.
    public static bool HasInputError(DependencyObject root)
    {
        if (root is UIElement element && element.IsVisible && element.IsEnabled && System.Windows.Controls.Validation.GetHasError(root)) return true;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (HasInputError(VisualTreeHelper.GetChild(root, i))) return true;
        return false;
    }
}
