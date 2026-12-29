using System.Windows;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Accounts;

public partial class StaffEditor : Window
{
    private readonly UserSession manager;
    private readonly StaffAccount row;
    private readonly bool reset;
    private readonly AccountFormValidation validation;

    public StaffEditor(UserSession manager, StaffAccount row, bool reset)
        : this(manager, row, reset, (name, token) =>
            AuthenticationService.TrungTenDangNhapAsync(manager, name, token, row.Id)) { }

    internal StaffEditor(UserSession manager, StaffAccount row, bool reset,
        Func<string, CancellationToken, Task<bool>> checkUsername)
    {
        if (!manager.IsManager) throw new UnauthorizedAccessException();
        InitializeComponent();
        this.manager = manager;
        this.row = row;
        this.reset = reset;
        Title = Heading.Text = reset ? "Đặt lại mật khẩu" : "Sửa thông tin nhân viên";
        Identity.Text = $"{row.Code} · {row.FullName} ({row.Username})";
        Save.Content = reset ? "Đặt lại mật khẩu" : "Lưu thay đổi";
        validation = new(Save, Error);
        if (reset)
        {
            Profile.Visibility = Visibility.Collapsed;
            validation.Watch(Password, PasswordError, () => AccountValidation.MatKhau(Password.Password));
            validation.Watch(Confirm, ConfirmError, () => AccountValidation.NhapLai(Password.Password, Confirm.Password));
        }
        else
        {
            Credentials.Visibility = Visibility.Collapsed;
            FullName.Text = row.FullName;
            Username.Text = row.Username;
            validation.Watch(FullName, FullNameError, () => AccountValidation.HoTen(FullName.Text));
            validation.WatchUsername(Username, UsernameError, checkUsername, row.Username);
        }
        validation.Refresh();
        Loaded += (_, _) => { if (reset) Password.FocusInput(); else FullName.Focus(); };
        Closing += (_, e) => e.Cancel = validation.Busy;
        Deactivated += (_, _) => { Password.HidePassword(); Confirm.HidePassword(); };
        Closed += (_, _) => { validation.Close(); Password.Clear(); Confirm.Clear(); };
    }

    private async void Luu(object sender, RoutedEventArgs e)
    {
        if (!Form.IsEnabled) return;
        Password.HidePassword();
        Confirm.HidePassword();
        if (!validation.BeginSubmit()) return;
        Form.IsEnabled = false;
        string? error = null;
        try
        {
            error = reset
                ? await AuthenticationService.DatLaiMatKhauAsync(manager, row, Password.Password)
                : await AuthenticationService.SuaNhanVienAsync(manager, row, FullName.Text, Username.Text);
        }
        catch (Exception ex)
        {
            error = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? "Chưa xác nhận được thay đổi. Hãy tải lại danh sách.";
        }
        finally
        {
            Password.Clear();
            Confirm.Clear();
            Form.IsEnabled = true;
            validation.EndSubmit(error == AccountValidation.DuplicateUsername, reset);
        }
        if (error == null) DialogResult = true;
        else if (validation.Duplicate) Username.Focus();
        else
        {
            Error.Text = error;
            if (reset) Password.FocusInput();
        }
    }
}
