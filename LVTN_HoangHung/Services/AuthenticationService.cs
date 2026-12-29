using System.Security.Cryptography;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Services;

public sealed class UserSession
{
    internal UserSession(int id, string fullName, string roleCode, string roleName)
    {
        Id = id;
        FullName = fullName;
        RoleName = roleName;
        IsManager = roleCode switch
        {
            CHUC_VU.QuanLy => true,
            CHUC_VU.NhanVien => false,
            _ => throw new ArgumentException("Chức vụ không hợp lệ.", nameof(roleCode))
        };
    }

    public int Id { get; }
    public string FullName { get; }
    public string RoleName { get; }
    public bool IsManager { get; }
}

public static partial class AuthenticationService
{
    private static Task<byte[]> BamMatKhauAsync(string password, byte[] salt) =>
        Task.Run(() => Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32));

    public static async Task<bool> CanKhoiTaoAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return !await db.Accounts.AnyAsync();
    }

    public static async Task<UserSession?> DangNhapAsync(string username, string password)
    {
        username = username.Trim();
        if (AccountValidation.TenDangNhap(username) != null || AccountValidation.MatKhau(password) != null) return null;

        await using var db = DbConnection.TaoNguCanhDuLieu();
        var account = await db.Accounts.AsNoTracking().Include(x => x.ChucVu)
            .SingleOrDefaultAsync(x => x.ten_dang_nhap == username);
        var hash = await BamMatKhauAsync(password, account?.mat_khau_salt ?? new byte[16]);
        if (account == null || !CryptographicOperations.FixedTimeEquals(hash, account.mat_khau_hash)
            || !account.trang_thai || account.ChucVu.ma_chuc_vu is not (CHUC_VU.QuanLy or CHUC_VU.NhanVien))
            return null;

        return new UserSession(account.ma_tk, account.ho_ten, account.ChucVu.ma_chuc_vu, account.ChucVu.ten_chuc_vu);
    }

    public static async Task<string?> DoiMatKhauAsync(UserSession session, string current, string password, string confirm)
    {
        var error = AccountValidation.MatKhau(current) ?? AccountValidation.MatKhauMoi(current, password)
            ?? AccountValidation.NhapLai(password, confirm);
        if (error != null) return error;

        await using var db = DbConnection.TaoNguCanhDuLieu();
        var account = db.Accounts.Where(x => x.ma_tk == session.Id && x.trang_thai);
        var saved = await account.Select(x => new { x.mat_khau_hash, x.mat_khau_salt }).SingleOrDefaultAsync();
        if (saved == null) return "Tài khoản không còn hoạt động. Hãy liên hệ quản lý.";
        var currentHash = await BamMatKhauAsync(current, saved.mat_khau_salt);
        if (!CryptographicOperations.FixedTimeEquals(currentHash, saved.mat_khau_hash))
            return AccountValidation.WrongCurrentPassword;

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = await BamMatKhauAsync(password, salt);
        // Không ghi đè nếu tài khoản vừa bị khóa hoặc mật khẩu đã đổi từ một máy khác.
        var count = await account.Where(x => x.mat_khau_hash == saved.mat_khau_hash && x.mat_khau_salt == saved.mat_khau_salt)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.mat_khau_hash, hash).SetProperty(x => x.mat_khau_salt, salt));
        return count == 1 ? null : "Tài khoản vừa thay đổi. Hãy đăng nhập lại để kiểm tra.";
    }

    // Chỉ chủ CSDL được khởi tạo lần đầu. Các lần sau chỉ quản lý đang hoạt động được thêm nhân viên.
    public static async Task<string?> TaoTaiKhoanAsync(UserSession? manager, string fullName, string username, string password)
    {
        fullName = fullName.Trim();
        username = username.Trim();
        if (manager is { IsManager: false }) return "Chỉ quản lý được tạo tài khoản.";
        if (KiemTraThongTin(fullName, username) is { } error) return error;
        if (AccountValidation.MatKhau(password) is { } passwordError) return passwordError;

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = await BamMatKhauAsync(password, salt);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        try
        {
            // Kiểm tra và ghi trong cùng câu lệnh để hai máy không cùng tạo quản lý đầu tiên.
            if (manager == null)
            {
                var created = await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.TAI_KHOAN (ten_dang_nhap, ho_ten, ma_chuc_vu, mat_khau_hash, mat_khau_salt)
                    SELECT {username}, {fullName}, 'QUAN_LY', {hash}, {salt}
                    WHERE IS_MEMBER('db_owner')=1
                      AND NOT EXISTS (SELECT 1 FROM dbo.TAI_KHOAN WITH (UPDLOCK, HOLDLOCK))
                    """);
                return created == 1 ? null : "Chỉ chủ CSDL có thể tạo quản lý khi chưa có tài khoản. Hãy mở lại ứng dụng hoặc liên hệ quản trị viên.";
            }

            var added = await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.TAI_KHOAN (ten_dang_nhap, ho_ten, ma_chuc_vu, mat_khau_hash, mat_khau_salt)
                SELECT {username}, {fullName}, 'NHAN_VIEN', {hash}, {salt}
                WHERE EXISTS (SELECT 1 FROM dbo.TAI_KHOAN WITH (HOLDLOCK)
                    WHERE ma_tk={manager.Id} AND ma_chuc_vu='QUAN_LY' AND trang_thai=1)
                """);
            return added == 1 ? null : "Tài khoản quản lý không còn quyền tạo nhân viên.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return AccountValidation.DuplicateUsername;
        }
    }
}
