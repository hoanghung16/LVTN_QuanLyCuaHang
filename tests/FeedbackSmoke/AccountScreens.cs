using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.Views.Shell;
using LVTN_HoangHung.Views.Accounts;
using LVTN_HoangHung.ViewModels;
using Views = LVTN_HoangHung.Views;

internal static partial class Program
{
    private static void CheckAccountScreens()
    {
        var login = new LoginWindow(false);
        Check(login.NamePanel.Visibility == Visibility.Collapsed && login.ConfirmPanel.Visibility == Visibility.Collapsed,
            "Login has no role selector or registration fields");
        Check(!login.Submit.IsEnabled && login.UsernameError.Text == "" && login.PasswordError.Text == "",
            "Pristine login disabled without errors");
        login.Username.Text = "sai ten";
        Check(login.UsernameError.Text.Contains("khoảng trắng"), "Invalid username as typed");
        login.Username.Text = "example";
        login.Password.Masked.Password = "  ";
        Check(login.PasswordError.Text.Contains("khoảng trắng") && login.UsernameError.Text == "" &&
            !login.Submit.IsEnabled && login.Session == null, "Reject whitespace login");
        login.Password.Masked.Password = "x";
        Check(login.Submit.IsEnabled && login.PasswordError.Text == "", "Correcting inputs enables login");
        login.Username.Text = new string('a', 51);
        Check(!login.Submit.IsEnabled && login.UsernameError.Text.Contains("50"), "Username length checked without truncation");
        login.Username.Text = "minh anh";
        var setup = new LoginWindow(true);
        setup.FullName.Text = "   ";
        Check(setup.FullNameError.Text.Length > 0, "Blank name as typed");
        setup.FullName.Text = new string('a',101);
        Check(setup.FullNameError.Text.Contains("100"), "Name length limit");
        setup.FullName.Text = "Nguyễn Minh Anh";
        setup.Username.Text = "example";
        static void Toggle(PasswordField field) => field.Eye.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        setup.Password.Masked.Password = "a";
        Toggle(setup.Password);
        Check(setup.Password.Revealed.Text == "a" && setup.Password.Masked.Visibility == Visibility.Collapsed
            && setup.Confirm.Revealed.Visibility == Visibility.Collapsed, "Reveal one field independently");
        setup.Password.Revealed.Text = "á 2";
        Toggle(setup.Password);
        Check(setup.Password.Masked.Password == "á 2" && setup.Password.Revealed.Text == ""
            && setup.Password.Revealed.Visibility == Visibility.Collapsed, "Keep edits when masking");
        setup.Submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(setup.ConfirmError.Text.Contains("nhập lại"), "Require confirmation");
        Toggle(setup.Confirm);
        setup.Confirm.Revealed.Text = "á 3";
        Check(setup.ConfirmError.Text.Contains("khớp") && !setup.Submit.IsEnabled, "Live mismatch while visible");
        setup.Confirm.Revealed.Text = "á 2";
        Check(setup.ConfirmError.Text == "" && setup.Submit.IsEnabled, "Matching password enables creation");
        setup.Password.Masked.Password = "a";
        Check(setup.ConfirmError.Text.Contains("khớp") && !setup.Submit.IsEnabled, "Recheck confirmation when password changes");
        Toggle(setup.Password);
        setup.Submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(setup.ConfirmError.Text.Contains("khớp") && setup.Session == null && setup.Confirm.Password == "á 2"
            && setup.Password.Revealed.Visibility == Visibility.Collapsed && setup.Confirm.Revealed.Visibility == Visibility.Collapsed,
            "Mask both fields and reject password mismatch");
        Check(setup.Password.Masked.MaxLength == 0 && setup.Password.Revealed.MaxLength == 0, "No fixed password length");
        setup.Username.Text = "minh.anh";
        foreach (var window in new[] { login, setup, new LoginWindow(false), new LoginWindow(true) })
        {
            var content = (FrameworkElement)window.Content!;
            window.Content = null;
            var isLogin = window.NamePanel.Visibility == Visibility.Collapsed;
            var name = (isLogin ? "login" : "setup") + (window == login || window == setup ? "-validation" : "");
            Render(content, name, 430, isLogin ? 426 : 608);
            window.Close();
        }

        var staffSession = new UserSession(2, "Nguyễn Minh Anh", "NHAN_VIEN", "Nhân viên");
        var staff = new Layout(staffSession, false);
        Check(staff.ChangePasswordButton.Visibility == Visibility.Visible, "Employee can open password change");
        var sales = staff.MainContent.Content;
        Check(sales is Views.Sales.SaleManagementView && staff.SessionRole.Text == "Nhân viên", "Staff home is sales");
        Render(staff, "staff", 1440, 900);
        foreach (var button in new[] { staff.DashboardNavButton, staff.ReportNavButton, staff.BrandNavButton,
            staff.CategoryNavButton, staff.ProductNavButton, staff.SupplierNavButton, staff.PurchaseNavButton,
            staff.PromotionNavButton, staff.SettingsNavButton, staff.AccountsNavButton })
        {
            Check(button.Visibility == Visibility.Collapsed, "Hidden " + button.Name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(staff.MainContent.Content == sales, "Blocked " + button.Name);
        }
        staff.CustomerNavButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(staff.MainContent.Content is Views.Customers.CustomerManagementView, "Open customers");
        staff.WarrantyNavButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(staff.MainContent.Content is Views.Warranties.WarrantyManagementView, "Open warranties");
        staff.SalesNavButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(staff.MainContent.Content == sales, "Return to sales");
        bool logout = false;
        staff.LogoutRequested += (_, _) => logout = true;
        staff.LogoutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(logout, "Logout requested");

        var manager = new UserSession(1, "Quản lý thử", "QUAN_LY", "Quản lý");
        foreach (var user in new[] { manager, staffSession })
        {
            var change = new ChangePasswordWindow(user);
            Check(change.Identity.Text.Contains(user.FullName) && !change.Save.IsEnabled &&
                change.CurrentError.Text == "" && change.PasswordError.Text == "" && change.ConfirmError.Text == "",
                "Pristine change password form for " + user.RoleName);
            change.Current.Masked.Password = " ";
            Check(change.CurrentError.Text.Contains("khoảng trắng"), "Block blank current password");
            change.Current.Masked.Password = "old";
            change.Password.Masked.Password = "old";
            change.Confirm.Masked.Password = "old";
            Check(change.PasswordError.Text.Contains("khác") && !change.Save.IsEnabled, "Block same password");
            Toggle(change.Current);
            Check(change.Current.Revealed.Text == "old" && change.Password.Revealed.Visibility == Visibility.Collapsed &&
                change.Confirm.Revealed.Visibility == Visibility.Collapsed, "Independent current password eye");
            change.Current.Revealed.Text = "original";
            Check(change.Save.IsEnabled, "Revalidate new password on current edit");
            Toggle(change.Password);
            change.Password.Revealed.Text = "  ";
            Check(!change.Save.IsEnabled && change.PasswordError.Text.Contains("khoảng trắng"), "Reject whitespace new password");
            change.Password.Revealed.Text = "a";
            Toggle(change.Confirm);
            change.Confirm.Revealed.Text = "a";
            Check(change.Save.IsEnabled && change.ConfirmError.Text == "", "All three visible fields accept valid input");
            change.Confirm.Revealed.Text = "b";
            Check(!change.Save.IsEnabled && change.ConfirmError.Text.Contains("khớp"), "Live mismatch on password change");
            change.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(new[] {change.Current, change.Password, change.Confirm}.All(field => field.Revealed.Visibility == Visibility.Collapsed &&
                field.Revealed.Text == ""), "Re-mask all change password fields on submit");
            if (user.IsManager) change.Confirm.Masked.Password = "a";
            var changeContent = (FrameworkElement)change.Content!;
            change.Content = null;
            Render(changeContent, user.IsManager ? "change-password" : "change-password-validation", 440, 454);
            change.Close();
            Check(change.Current.Password == "" && change.Password.Password == "" && change.Confirm.Password == "",
                "Clear all passwords on close");
        }
        CheckDuplicateLookup(manager);
        var accounts = new AccountManagementView(manager, false);
        var model = (AccountManagementViewModel)accounts.DataContext;
        var employee = new StaffAccount(2, "Nguyễn Minh Anh", "minhanh", true);
        model.NapDanhSach([employee, new(3, "Trần Quốc Bảo", "bao.tran", false), new(4, "Lê Hà Linh", "linh.le", true)]);
        Render(accounts, "accounts", 1120, 720);
        CheckTypography(accounts);
        model.Search = "nguyen";
        Check(model.Rows.Single() == employee, "Search staff without accents");
        model.Search = "";
        model.Filter = 2;
        Check(model.Rows.Single().Id == 3, "Show locked accounts");
        var editor = new StaffEditor(manager, employee, false);
        Check(editor.FullName.Text == employee.FullName && editor.Username.Text == employee.Username
            && editor.Credentials.Visibility == Visibility.Collapsed && editor.Save.IsEnabled, "Edit employee profile");
        editor.FullName.Text = "   ";
        Check(!editor.Save.IsEnabled && editor.FullNameError.Text.Contains("họ"), "Reject empty staff name as typed");
        editor.FullName.Text = new string('a', 101);
        Check(!editor.Save.IsEnabled && editor.FullNameError.Text.Contains("100"), "Show staff name limit");
        editor.FullName.Text = employee.FullName;
        editor.Username.Text = new string('a', 51);
        Check(!editor.Save.IsEnabled && editor.UsernameError.Text.Contains("50"), "Show staff username limit");
        editor.Username.Text = "minh anh";
        Check(!editor.Save.IsEnabled && editor.UsernameError.Text.Contains("khoảng trắng"), "Block invalid employee login");
        editor.Username.Text = employee.Username;
        Check(editor.Save.IsEnabled && editor.UsernameError.Text == "" && editor.FullNameError.Text == "",
            "Keep original username without lookup");
        editor.Close();
        var reset = new StaffEditor(manager, employee, true);
        Check(!reset.Save.IsEnabled && reset.PasswordError.Text == "" && reset.ConfirmError.Text == "",
            "Reset starts disabled without errors");
        reset.Password.Masked.Password = "  ";
        Check(!reset.Save.IsEnabled && reset.PasswordError.Text.Contains("khoảng trắng"), "Block whitespace reset password");
        reset.Password.Masked.Password = "a";
        reset.Confirm.Masked.Password = "b";
        Check(!reset.Save.IsEnabled && reset.ConfirmError.Text.Contains("khớp"), "Live reset mismatch");
        Toggle(reset.Confirm);
        reset.Confirm.Revealed.Text = "a";
        Check(reset.Save.IsEnabled && reset.ConfirmError.Text == "", "Matching visible reset password");
        Toggle(reset.Password);
        reset.Password.Revealed.Text = "abc";
        Check(!reset.Save.IsEnabled && reset.ConfirmError.Text.Contains("khớp"), "Recheck reset after changing first password");
        reset.Save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(reset.ConfirmError.Text.Contains("khớp") && reset.Confirm.Password == "a" &&
            reset.Password.Revealed.Visibility == Visibility.Collapsed, "Mask reset without discarding input");
        var resetContent = (FrameworkElement)reset.Content!;
        reset.Content = null;
        Render(resetContent, "reset-validation", 440, 368);
        reset.Close();
        var invoice = InvoiceDocumentBuilder.TaoHoaDonMau();
        var document = InvoiceDocumentBuilder.TaoBanInHoaDon(invoice, sample: true);
        var text = new System.Windows.Documents.TextRange(document.ContentStart, document.ContentEnd).Text;
        Check(text.Contains("Người bán: " + invoice.SellerName), "Seller printed on invoice");
    }

    private static void CheckDuplicateLookup(UserSession manager)
    {
        var frame = new DispatcherFrame();
        Exception? failure = null;
        Dispatcher.CurrentDispatcher.InvokeAsync(async () =>
        {
            var stale = new TaskCompletionSource<bool>();
            var started = new TaskCompletionSource();
            int calls = 0;
            var form = new LoginWindow(false, manager, (_, name, _) =>
            {
                calls++;
                if (name == "old") { started.SetResult(); return stale.Task; }
                return Task.FromResult(name == "taken");
            });
            try
            {
                form.FullName.Text = "Nhân viên";
                form.Password.Masked.Password = form.Confirm.Masked.Password = "x";
                form.Username.Text = "a";
                form.Username.Text = "old";
                Check(!form.Submit.IsEnabled, "Wait for username lookup");
                await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
                form.Username.Text = "taken";
                await Task.Delay(600);
                Check(!form.Submit.IsEnabled && form.UsernameError.Text.Contains("sử dụng") && calls == 2,
                    "Debounce and reject duplicate");
                form.Username.Text = "available";
                await Task.Delay(600);
                stale.SetResult(true);
                await Dispatcher.Yield();
                Check(form.Submit.IsEnabled && form.UsernameError.Text == "", "Ignore stale username result");
                var row = new StaffAccount(2, "Nguyễn Minh Anh", "minhanh", true);
                var editor = new StaffEditor(manager, row, false, (name, _) => Task.FromResult(name == "bao.tran"));
                editor.Username.Text = "bao.tran";
                Check(!editor.Save.IsEnabled && editor.UsernameError.Text.Contains("Đang kiểm tra"), "Wait for staff lookup");
                await Task.Delay(600);
                Check(!editor.Save.IsEnabled && editor.UsernameError.Text.Contains("sử dụng"), "Reject duplicate employee login");
                var content = (FrameworkElement)editor.Content!;
                editor.Content = null;
                Render(content, "edit-validation", 440, 368);
                editor.Username.Text = "minhanh2";
                await Task.Delay(600);
                Check(editor.Save.IsEnabled && editor.UsernameError.Text == "", "Allow available employee login");
                editor.Username.Text = "bao.tran";
                editor.Username.Text = row.Username;
                await Task.Delay(500);
                Check(editor.Save.IsEnabled && editor.UsernameError.Text == "", "Cancel employee lookup on restoring original");
                editor.Close();
            }
            catch (Exception ex) { failure = ex; }
            finally { form.Close(); frame.Continue = false; }
        });
        Dispatcher.PushFrame(frame);
        if (failure != null) throw failure;
    }
}
