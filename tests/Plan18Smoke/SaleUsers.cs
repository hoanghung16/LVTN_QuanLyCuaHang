using LVTN_HoangHung.Services;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Models;
using System.Security.Cryptography;
using static LVTN_HoangHung.Services.AuthenticationService;

// Chỉ gọi sau khi xác minh CSDL kiểm thử dùng một lần.
internal static class SaleUsers
{
    public static async Task<(UserSession Manager, UserSession Employee)> CreateAsync()
    {
        var password = Guid.NewGuid().ToString("N");
        var key = Guid.NewGuid().ToString("N");
        var salt = RandomNumberGenerator.GetBytes(16);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        db.Accounts.Add(new TAI_KHOAN {
            ten_dang_nhap = "qa_manager" + key, ho_ten = "Quản lý thử", ma_chuc_vu = CHUC_VU.QuanLy,
            mat_khau_salt = salt, mat_khau_hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32)
        });
        await db.SaveChangesAsync();
        var manager = await DangNhapAsync("qa_manager" + key, password) ?? throw new Exception("Missing test manager");
        if (await TaoTaiKhoanAsync(manager, "Người bán thử", "qa_employee" + key, password) is { } staffError)
            throw new Exception(staffError);
        var employee = await DangNhapAsync("qa_employee" + key, password) ?? throw new Exception("Missing test seller");
        return (manager, employee);
    }
}
