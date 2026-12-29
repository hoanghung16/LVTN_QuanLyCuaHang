using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.Views.Shell;

namespace LVTN_HoangHung.Views.Accounts;

// Các biểu mẫu tài khoản dùng chung quy tắc báo lỗi khi nhập và khi rời ô.
internal sealed class AccountFormValidation(Button submit, TextBlock error)
{
    private sealed record Field(Control Input, TextBlock Message, Func<string?> Validate);
    private readonly List<Field> fields = [];
    private readonly HashSet<Control> touched = [];
    private TextBox? username;
    private Func<string, CancellationToken, Task<bool>>? checkUsername;
    private string? originalUsername;
    private CancellationTokenSource? checking;
    private bool lookupFailed;
    public bool Duplicate { get; private set; }
    public bool Busy { get; private set; }

    public void Watch(Control input, TextBlock message, Func<string?> validate)
    {
        fields.Add(new(input, message, validate));
        if (input is TextBox text) text.TextChanged += (_, _) => Changed(input);
        else if (input is PasswordField password) password.PasswordChanged += (_, _) => Changed(input);
        input.IsKeyboardFocusWithinChanged += (_, e) =>
        {
            if ((bool)e.NewValue || Busy) return;
            touched.Add(input);
            Refresh();
        };
    }

    public void WatchUsername(TextBox input, TextBlock message,
        Func<string, CancellationToken, Task<bool>>? lookup, string? original = null)
    {
        username = input;
        checkUsername = lookup;
        originalUsername = original;
        Watch(input, message, () => AccountValidation.TenDangNhap(input.Text)
            ?? (Duplicate ? AccountValidation.DuplicateUsername : null));
    }

    private void Changed(Control input)
    {
        if (Busy) return;
        touched.Add(input);
        error.Text = "";
        if (input == username && checkUsername != null)
        {
            checking?.Cancel();
            checking = null;
            Duplicate = lookupFailed = false;
            var name = username.Text.Trim();
            if (name != originalUsername && AccountValidation.TenDangNhap(name) == null)
            {
                checking = new CancellationTokenSource();
                _ = CheckUsernameAsync(name, checking);
            }
        }
        Refresh();
    }

    private async Task CheckUsernameAsync(string name, CancellationTokenSource request)
    {
        try
        {
            await Task.Delay(350, request.Token);
            var exists = await checkUsername!(name, request.Token);
            if (!request.IsCancellationRequested) Duplicate = exists;
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception)
        {
            // Khi tra cứu lỗi, SQL vẫn kiểm tra tên duy nhất lúc lưu.
            if (!request.IsCancellationRequested) lookupFailed = true;
        }
        finally
        {
            if (checking == request)
            {
                checking = null;
                if (!Busy) Refresh();
            }
            request.Dispose();
        }
    }

    public void Refresh()
    {
        var valid = !Busy && checking == null;
        foreach (var (input, label, validate) in fields)
        {
            var issue = validate();
            valid &= issue == null;
            var showError = issue != null && touched.Contains(input);
            var frame = input is PasswordField password ? (FrameworkElement)password.Frame : input;
            var property = input is PasswordField ? Border.BorderBrushProperty : Control.BorderBrushProperty;
            if (showError) frame.SetResourceReference(property, "DangerBrush");
            else frame.ClearValue(property);
            if (input == username && (checking != null || lookupFailed))
            {
                label.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                label.Text = checking != null ? "Đang kiểm tra tên đăng nhập…" : "Chưa kiểm tra được tên. Sẽ kiểm tra lại khi lưu.";
            }
            else
            {
                label.ClearValue(TextBlock.ForegroundProperty);
                label.Text = showError ? issue : "";
            }
            AutomationProperties.SetHelpText(input, label.Text);
        }
        submit.IsEnabled = valid;
    }

    public bool BeginSubmit()
    {
        if (Busy) return false;
        foreach (var field in fields) touched.Add(field.Input);
        Refresh();
        if (!submit.IsEnabled) return false;
        error.Text = "";
        Busy = true;
        return true;
    }

    public void EndSubmit(bool duplicate, bool clearFeedback)
    {
        if (clearFeedback) touched.Clear();
        Duplicate = duplicate;
        lookupFailed = false;
        Busy = false;
        Refresh();
    }

    public void Close()
    {
        Busy = true;
        checking?.Cancel();
    }
}
