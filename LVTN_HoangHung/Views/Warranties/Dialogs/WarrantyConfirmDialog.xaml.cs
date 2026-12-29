using System.Windows.Controls;
using System.Windows;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Warranties.Dialogs;

public partial class WarrantyConfirmDialog : UserControl
{
    public WarrantyConfirmDialog() => InitializeComponent();
    public void FocusConfirm() => ConfirmButton.Focus();

    private void XuLyXacNhan(object sender, RoutedEventArgs e)
    {
        if (DataContext is not WarrantyManagementViewModel vm) return;
        if (WarrantyEditor.CoLoiNhapLieu(this))
        {
            vm.Notice = vm.IsCancelDialog ? "Kiểm tra lại lý do hủy." : "Kiểm tra ngày bàn giao trước khi xác nhận.";
            return;
        }
        vm.XacNhanCommand.Execute(null);
    }
}
