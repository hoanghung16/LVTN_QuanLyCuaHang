using System.Windows.Controls;
using System.Windows;

namespace LVTN_HoangHung.Views.Warranties.Dialogs;

public partial class AddWarrantyForm : UserControl
{
    public AddWarrantyForm() => InitializeComponent();
    public void FocusSerial() => Editor.FocusSerial();
    private void LuuPhieuBaoHanh(object sender, RoutedEventArgs e) => Editor.LuuPhieuHienTai();
}
