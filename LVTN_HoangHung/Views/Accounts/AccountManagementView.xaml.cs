using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Shell;

namespace LVTN_HoangHung.Views.Accounts;

public partial class AccountManagementView : UserControl
{
    private readonly UserSession manager;
    private readonly AccountManagementViewModel model;

    public AccountManagementView(UserSession manager, bool autoLoad = true)
    {
        this.manager = manager;
        model = new AccountManagementViewModel(manager);
        InitializeComponent();
        DataContext = model;
        if (autoLoad) Loaded += async (_, _) => await model.TaiAsync();
    }

    private async void TaiLai(object sender, RoutedEventArgs e) => await model.TaiAsync();

    private async void ThemNhanVien(object sender, RoutedEventArgs e)
    {
        var dialog = new LoginWindow(false, manager) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            model.Search = "";
            model.Filter = 0;
            await model.TaiAsync("Đã tạo tài khoản nhân viên.");
        }
    }

    private async void SuaNhanVien(object sender, RoutedEventArgs e) => await MoBieuMauAsync(sender, false);
    private async void DatLaiMatKhau(object sender, RoutedEventArgs e) => await MoBieuMauAsync(sender, true);

    private async Task MoBieuMauAsync(object sender, bool reset)
    {
        if (sender is not Button { DataContext: StaffAccount row }) return;
        var dialog = new StaffEditor(manager, row, reset) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await model.TaiAsync(reset ? "Đã đặt lại mật khẩu." : "Đã cập nhật thông tin nhân viên.");
    }

    private async void DoiTrangThai(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: StaffAccount row }) return;
        var message = $"{row.ToggleAction} tài khoản {row.Username} của {row.FullName}?";
        if (MessageBox.Show(Window.GetWindow(this), message, "Xác nhận thay đổi", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            await model.DoiTrangThaiAsync(row);
    }
}
