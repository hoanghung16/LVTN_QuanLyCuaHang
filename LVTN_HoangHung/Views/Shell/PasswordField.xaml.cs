using System.Windows;
using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Shell;

public partial class PasswordField : UserControl
{
    public event EventHandler? PasswordChanged;

    public PasswordField()
    {
        InitializeComponent();
        Masked.PasswordChanged += (_, _) => { if (!IsRevealed) PasswordChanged?.Invoke(this, EventArgs.Empty); };
        Revealed.TextChanged += (_, _) => { if (IsRevealed) PasswordChanged?.Invoke(this, EventArgs.Empty); };
    }

    private bool IsRevealed => Revealed.Visibility == Visibility.Visible;
    public string Password => IsRevealed ? Revealed.Text : Masked.Password;

    private void TogglePassword(object sender, RoutedEventArgs e)
    {
        if (IsRevealed) HidePassword();
        else
        {
            Revealed.Text = Masked.Password;
            Revealed.Visibility = Slash.Visibility = Visibility.Visible;
            Masked.Visibility = Visibility.Collapsed;
            Masked.Clear();
            Eye.ToolTip = "Ẩn mật khẩu";
            Revealed.CaretIndex = Revealed.Text.Length;
        }
        FocusInput();
    }

    public void HidePassword()
    {
        if (!IsRevealed) return;
        Masked.Password = Revealed.Text;
        Revealed.Visibility = Slash.Visibility = Visibility.Collapsed;
        Revealed.Clear();
        Masked.Visibility = Visibility.Visible;
        Eye.ToolTip = "Hiện mật khẩu";
    }

    public void FocusInput()
    {
        if (IsRevealed) Revealed.Focus();
        else Masked.Focus();
    }

    public void Clear()
    {
        HidePassword();
        Masked.Clear();
    }
}
