using System.Windows;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.Views.Accounts;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Views.Shell;

public partial class LoginWindow : Window
{
    private readonly UserSession? manager;
    private bool creating;
    private readonly AccountFormValidation validation;
    public UserSession? Session { get; private set; }

    public LoginWindow(bool setup, UserSession? manager = null)
        : this(setup, manager, (user, name, token) => AuthenticationService.TrungTenDangNhapAsync(user, name, token)) { }

    internal LoginWindow(bool setup, UserSession? manager,
        Func<UserSession, string, CancellationToken, Task<bool>> checkUsername)
    {
        InitializeComponent();
        this.manager = manager;
        if (manager != null) WindowStartupLocation = WindowStartupLocation.CenterOwner;
        MaxHeight = SystemParameters.WorkArea.Height;
        creating = setup || manager != null;
        if (creating)
        {
            Title = Heading.Text = setup ? "Tạo tài khoản quản lý" : "Tạo tài khoản nhân viên";
            Hint.Text = "Chọn mật khẩu và nhập lại để xác nhận.";
            Submit.Content = "Tạo tài khoản";
        }
        else HienDangNhap();

        validation = new(Submit, Error);
        validation.Watch(FullName, FullNameError, () => creating ? AccountValidation.HoTen(FullName.Text) : null);
        validation.WatchUsername(Username, UsernameError, manager == null ? null :
            (name, token) => checkUsername(manager, name, token));
        validation.Watch(Password, PasswordError, () => AccountValidation.MatKhau(Password.Password));
        validation.Watch(Confirm, ConfirmError, () => creating ? AccountValidation.NhapLai(Password.Password, Confirm.Password) : null);
        validation.Refresh();
        Loaded += (_, _) => { if (creating) FullName.Focus(); else Username.Focus(); };
        Closing += (_, e) => e.Cancel = validation.Busy;
        Deactivated += (_, _) => { Password.HidePassword(); Confirm.HidePassword(); };
        Closed += (_, _) =>
        {
            validation.Close();
            Password.Clear();
            Confirm.Clear();
        };
    }

    private void HienDangNhap()
    {
        creating = false;
        NamePanel.Visibility = ConfirmPanel.Visibility = Visibility.Collapsed;
        Title = Heading.Text = "Đăng nhập";
        Hint.Text = "Nhập tài khoản cửa hàng để bắt đầu làm việc.";
        Submit.Content = "Đăng nhập";
    }

    private async void XacNhan(object sender, RoutedEventArgs e)
    {
        Password.HidePassword();
        Confirm.HidePassword();
        if (!validation.BeginSubmit()) return;
        var duplicate = false;
        Form.IsEnabled = false;
        Submit.Content = "Đang xử lý…";
        var done = false;
        try
        {
            if (creating)
            {
                var error = await AuthenticationService.TaoTaiKhoanAsync(manager, FullName.Text, Username.Text, Password.Password);
                if (error == AccountValidation.DuplicateUsername) duplicate = true;
                else if (error != null) Error.Text = error;
                else if (manager != null) done = true;
                else
                {
                    HienDangNhap();
                    Hint.Text = "Đã tạo tài khoản quản lý. Nhập mật khẩu để đăng nhập.";
                }
            }
            else
            {
                Session = await AuthenticationService.DangNhapAsync(Username.Text, Password.Password);
                done = Session != null;
                if (!done) Error.Text = "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Lỗi xác thực: {0}", ex.GetType().Name);
            Error.Text = "Không thể xác nhận tài khoản. Kiểm tra kết nối và quyền truy cập CSDL rồi thử lại.";
        }
        finally
        {
            if (!creating || done)
            {
                Password.Clear();
                Confirm.Clear();
            }
            Form.IsEnabled = true;
            Submit.Content = creating ? "Tạo tài khoản" : "Đăng nhập";
            validation.EndSubmit(duplicate, !creating || done);
        }
        if (done) DialogResult = true;
        else if (duplicate) Username.Focus();
        else Password.FocusInput();
    }
}
