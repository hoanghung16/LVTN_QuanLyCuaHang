using System.Transactions;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Services;
using Microsoft.EntityFrameworkCore;
using static LVTN_HoangHung.Services.AuthenticationService;

internal static class AccountChecks
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    public static async Task RunAsync()
    {
        Check(await CanKhoiTaoAsync(), "Empty LocalDB account fixture");
        using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            string password = "x";
            Check(await TaoTaiKhoanAsync(null, "Quản lý", "admin", "") != null, "Reject empty password");
            Check(await TaoTaiKhoanAsync(null, "Quản lý", "admin", "   ") != null, "Reject whitespace password");
            Check(await TaoTaiKhoanAsync(null, "Quản lý", "admin", password) == null, "Create first manager");
            Check(!await CanKhoiTaoAsync() && await TaoTaiKhoanAsync(null, "Second", "second", password) != null,
                "Reject repeated setup");
            Check(await DangNhapAsync("admin", password + " ") == null && await DangNhapAsync("unknown", password) == null,
                "Reject wrong password and unknown account");
            var manager = await DangNhapAsync(" ADMIN ", password);
            Check(manager is { IsManager: true, RoleName: "Quản lý" }, "Manager authentication");
            Check(await TrungTenDangNhapAsync(manager!, " ADMIN ", default) &&
                !await TrungTenDangNhapAsync(manager!, "staff", default), "Username check matches SQL comparison");
            Check(await TaoTaiKhoanAsync(manager, "Nhân viên A", "staff", password) == null, "Add employee");
            Check(await TaoTaiKhoanAsync(manager, "Nhân viên B", "STAFF", password) != null, "Reject duplicate username");
            var staff = await DangNhapAsync("staff", password);
            Check(staff is { IsManager: false, RoleName: "Nhân viên" }, "Employee authentication");
            Check(await TaoTaiKhoanAsync(staff, "Nhân viên B", "staff2", password) != null, "Reject employee provisioning");
            await using var db = DbConnection.TaoNguCanhDuLieu();
            var rows = await db.Accounts.ToListAsync();
            Check(rows.Count == 2 && !rows[0].mat_khau_hash.SequenceEqual(rows[1].mat_khau_hash)
                && !rows[0].mat_khau_salt.SequenceEqual(rows[1].mat_khau_salt), "Distinct password salts and hashes");
            var employee = (await TaiNhanVienAsync(manager!)).Single();
            Check(employee.Id == staff!.Id && employee.Active, "List employees only");
            Check(await DoiMatKhauAsync(manager!, "wrong", "m", "m") != null &&
                await DoiMatKhauAsync(manager!, password, "m", "n") != null &&
                await DoiMatKhauAsync(manager!, password, password, password) != null &&
                await DoiMatKhauAsync(manager!, password, "  ", "  ") != null &&
                await DoiMatKhauAsync(manager!, "", "m", "m") != null, "Reject invalid self-service password changes");
            Check(await DoiMatKhauAsync(manager!, password, "m", "m") == null &&
                await DangNhapAsync("admin", password) == null &&
                (await DangNhapAsync("admin", "m"))?.Id == manager!.Id &&
                (await DangNhapAsync("staff", password))?.Id == staff.Id, "Manager changes only own password");
            Check(await DoiMatKhauAsync(staff, "m", "s", "s") != null &&
                await DoiMatKhauAsync(staff, password, "s ", "s ") == null &&
                await DangNhapAsync("staff", password) == null && await DangNhapAsync("staff", "s") == null &&
                (await DangNhapAsync("staff", "s "))?.Id == staff.Id &&
                (await DangNhapAsync("admin", "m"))?.Id == manager!.Id, "Employee changes only own password without trimming");
            var previousSalt = rows.Single(x => x.ma_tk == staff.Id).mat_khau_salt;
            var newSalt = await db.Accounts.AsNoTracking().Where(x => x.ma_tk == staff.Id).Select(x => x.mat_khau_salt).SingleAsync();
            Check(!previousSalt.SequenceEqual(newSalt), "Password change generates a fresh salt");
            password = "s ";
            Check(!await TrungTenDangNhapAsync(manager!, "STAFF", default, employee.Id) &&
                await TrungTenDangNhapAsync(manager!, "ADMIN", default, employee.Id),
                "Exclude only edited employee from duplicate lookup");
            async Task Denied(Func<Task> operation)
            {
                try { await operation(); }
                catch (UnauthorizedAccessException) { return; }
                throw new Exception("Employee accessed account management");
            }
            await Denied(() => TaiNhanVienAsync(staff));
            await Denied(() => TrungTenDangNhapAsync(staff, "admin", default));
            await Denied(() => SuaNhanVienAsync(staff, employee, "Test", "test"));
            await Denied(() => DatLaiMatKhauAsync(staff, employee, "new"));
            await Denied(() => DoiTrangThaiAsync(staff, employee));
            var forged = new StaffAccount(manager!.Id, manager.FullName, "admin", true);
            Check(await DoiTrangThaiAsync(manager, forged) != null && await DatLaiMatKhauAsync(manager, forged, "new") != null,
                "Cannot target manager");
            Check(await SuaNhanVienAsync(manager, employee, "Tên mới", "admin") != null, "Reject duplicate on edit");
            Check(await SuaNhanVienAsync(manager, employee, "Tên mới", "renamed") == null &&
                await DangNhapAsync("staff", password) == null &&
                (await DangNhapAsync("renamed", password))?.FullName == "Tên mới", "Change name and login");
            Check(await DoiTrangThaiAsync(manager, employee) != null, "Stale account update rejected");
            employee = (await TaiNhanVienAsync(manager)).Single();
            Check(await DoiTrangThaiAsync(manager, employee) == null && await DangNhapAsync("renamed", password) == null, "Lock employee");
            Check(await DoiMatKhauAsync(staff, password, "blocked", "blocked") != null, "Locked employee cannot change password");
            Check(await TrungTenDangNhapAsync(manager, "renamed", default), "Locked usernames remain reserved");
            Check(await TrungTenDangNhapAsync(manager, "RENAMED", default, manager.Id), "Lock does not release username on edit");
            employee = (await TaiNhanVienAsync(manager)).Single();
            Check(await DatLaiMatKhauAsync(manager, employee, " ") != null &&
                await DatLaiMatKhauAsync(manager, employee, "y") == null && await DangNhapAsync("renamed", "y") == null,
                "Password reset preserves lock");
            Check(await DoiTrangThaiAsync(manager, employee) == null && await DangNhapAsync("renamed", password) == null &&
                (await DangNhapAsync("renamed", "y"))?.Id == staff.Id, "Unlock and use only new password");
            Check(await DoiMatKhauAsync(staff, password, "stale", "stale") != null &&
                (await DangNhapAsync("renamed", "y"))?.Id == staff.Id, "Old password cannot override a manager reset");
            var longPassword = new string('a', 128) + "Đ";
            Check(await TaoTaiKhoanAsync(manager, "Nhân viên C", "staff3", longPassword) == null
                && await DangNhapAsync("staff3", longPassword) != null
                && await DangNhapAsync("staff3", longPassword[..128]) == null, "Keep passwords longer than 128 characters intact");
            await db.Accounts.ExecuteUpdateAsync(set => set.SetProperty(x => x.trang_thai, false));
            Check(await DangNhapAsync("renamed", "y") == null, "Reject disabled employee");
            Check(await DatLaiMatKhauAsync(manager, employee, "test") != null, "Disabled manager cannot reset employee");
            Check(await TaoTaiKhoanAsync(manager, "Nhân viên B", "staff2", password) != null,
                "Recheck manager permission at insert");
        }
        Check(await CanKhoiTaoAsync(), "Rollback test accounts");
    }
}
