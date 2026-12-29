using System.Windows;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Accounts;

public partial class ChangePasswordWindow : Window
{
    private readonly UserSession session;
    private readonly AccountFormValidation validation;
    private bool wrongCurrent;

    public ChangePasswordWindow(UserSession session)
    {
        InitializeComponent();
        this.session = session;
        MaxHeight = SystemParameters.WorkArea.Height;
        Identity.Text = $"{session.FullName} · {session.RoleName}";
        validation = new(Save, Error);
        Current.PasswordChanged += (_, _) => wrongCurrent = false;
        validation.Watch(Current, CurrentError, () => wrongCurrent
            ? AccountValidation.WrongCurrentPassword : AccountValidation.MatKhau(Current.Password));
        validation.Watch(Password, PasswordError, () => AccountValidation.MatKhauMoi(Current.Password, Password.Password));
        validation.Watch(Confirm, ConfirmError, () => AccountValidation.NhapLai(Password.Password, Confirm.Password));
        validation.Refresh();
        Loaded += (_, _) => Current.FocusInput();
        Closing += (_, e) => e.Cancel = validation.Busy;
        Deactivated += (_, _) => AnMatKhau();
        Closed += (_, _) =>
        {
            validation.Close();
            Current.Clear();
            Password.Clear();
            Confirm.Clear();
        };
    }

    private void AnMatKhau()
    {
        Current.HidePassword();
        Password.HidePassword();
        Confirm.HidePassword();
    }

    private async void Luu(object sender, RoutedEventArgs e)
    {
        AnMatKhau();
        if (!validation.BeginSubmit()) return;
        Form.IsEnabled = false;
        Save.Content = "Đang lưu…";
        string? error;
        try
        {
            error = await AuthenticationService.DoiMatKhauAsync(session, Current.Password, Password.Password, Confirm.Password);
            if (error == AccountValidation.WrongCurrentPassword)
            {
                Current.Clear();
                wrongCurrent = true;
            }
        }
        catch (Exception ex)
        {
            error = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? "Chưa xác nhận được kết quả đổi mật khẩu. Hãy kiểm tra kết nối.";
        }
        finally
        {
            Form.IsEnabled = true;
            Save.Content = "Đổi mật khẩu";
            validation.EndSubmit(duplicate: false, clearFeedback: false);
        }
        if (error == null) DialogResult = true;
        else if (wrongCurrent) Current.FocusInput();
        else Error.Text = error;
    }
}
