using System.Security.Cryptography;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Services;

public sealed record StaffAccount(int Id, string FullName, string Username, bool Active)
{
    public string Code => $"NV{Id:D3}";
    public string Status => Active ? "Hoạt động" : "Đã khóa";
    public string ToggleAction => Active ? "Khóa" : "Mở khóa";
}

public static partial class AuthenticationService
{
    private const string Conflict = "Tài khoản đã thay đổi hoặc bạn không còn quyền thao tác. Hãy tải lại danh sách.";

    private static string? KiemTraThongTin(string fullName, string username) =>
        AccountValidation.HoTen(fullName) ?? AccountValidation.TenDangNhap(username);

    public static async Task<bool> TrungTenDangNhapAsync(UserSession manager, string username, CancellationToken token, int? exceptId = null)
    {
        if (!manager.IsManager) throw new UnauthorizedAccessException();
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var name = username.Trim();
        return await db.Accounts.AnyAsync(x => x.ma_tk != exceptId && x.ten_dang_nhap == name &&
            db.Accounts.Any(m => m.ma_tk == manager.Id && m.trang_thai && m.ma_chuc_vu == CHUC_VU.QuanLy), token);
    }

    // Kiểm tra lại quyền trong chính câu truy vấn, kể cả khi phiên đã mở từ trước.
    private static IQueryable<TAI_KHOAN> NhanVien(AppDbContext db, UserSession manager)
    {
        if (!manager.IsManager) throw new UnauthorizedAccessException("Chỉ quản lý được truy cập tài khoản nhân viên.");
        return db.Accounts.Where(x => x.ma_chuc_vu == CHUC_VU.NhanVien && x.ma_tk != manager.Id &&
            db.Accounts.Any(m => m.ma_tk == manager.Id && m.trang_thai && m.ma_chuc_vu == CHUC_VU.QuanLy));
    }

    private static IQueryable<TAI_KHOAN> TaiKhoanCanSua(AppDbContext db, UserSession manager, StaffAccount original) =>
        NhanVien(db, manager).Where(x => x.ma_tk == original.Id && x.trang_thai == original.Active
            && x.ten_dang_nhap == original.Username && x.ho_ten == original.FullName);

    public static async Task<List<StaffAccount>> TaiNhanVienAsync(UserSession manager)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return await NhanVien(db, manager).OrderBy(x => x.ho_ten).ThenBy(x => x.ma_tk)
            .Select(x => new StaffAccount(x.ma_tk, x.ho_ten, x.ten_dang_nhap, x.trang_thai)).ToListAsync();
    }

    public static async Task<string?> SuaNhanVienAsync(UserSession manager, StaffAccount original,
        string fullName, string username)
    {
        fullName = fullName.Trim();
        username = username.Trim();
        if (KiemTraThongTin(fullName, username) is { } error) return error;
        await using var db = DbConnection.TaoNguCanhDuLieu();
        try
        {
            var count = await TaiKhoanCanSua(db, manager, original).ExecuteUpdateAsync(s =>
                s.SetProperty(x => x.ho_ten, fullName).SetProperty(x => x.ten_dang_nhap, username));
            return count == 1 ? null : Conflict;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return AccountValidation.DuplicateUsername;
        }
    }

    public static async Task<string?> DatLaiMatKhauAsync(UserSession manager, StaffAccount original, string password)
    {
        if (AccountValidation.MatKhau(password) is { } error) return error;
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var account = TaiKhoanCanSua(db, manager, original);
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = await BamMatKhauAsync(password, salt);
        var count = await account.ExecuteUpdateAsync(s =>
            s.SetProperty(x => x.mat_khau_hash, hash).SetProperty(x => x.mat_khau_salt, salt));
        return count == 1 ? null : Conflict;
    }

    public static async Task<string?> DoiTrangThaiAsync(UserSession manager, StaffAccount original)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var count = await TaiKhoanCanSua(db, manager, original)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.trang_thai, !original.Active));
        return count == 1 ? null : Conflict;
    }
}
