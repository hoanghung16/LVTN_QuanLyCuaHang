namespace LVTN_HoangHung.Validation;

public static class AccountValidation
{
    public const string DuplicateUsername = "Tên đăng nhập đã được sử dụng.";
    public const string WrongCurrentPassword = "Mật khẩu hiện tại không đúng.";

    public static string? HoTen(string value) => value.Trim().Length switch
    {
        0 => "Vui lòng nhập họ và tên.",
        > 100 => "Họ và tên tối đa 100 ký tự.",
        _ => null
    };

    public static string? TenDangNhap(string value)
    {
        value = value.Trim();
        if (value.Length == 0) return "Vui lòng nhập tên đăng nhập.";
        if (value.Length > 50) return "Tên đăng nhập tối đa 50 ký tự.";
        return value.Any(char.IsWhiteSpace) ? "Tên đăng nhập không được chứa khoảng trắng." : null;
    }

    public static string? MatKhau(string value)
    {
        if (value.Length == 0) return "Vui lòng nhập mật khẩu.";
        return string.IsNullOrWhiteSpace(value) ? "Mật khẩu không được chỉ gồm khoảng trắng." : null;
    }

    public static string? MatKhauMoi(string current, string password)
    {
        if (MatKhau(password) is { } error) return error;
        return current == password ? "Mật khẩu mới phải khác mật khẩu hiện tại." : null;
    }

    public static string? NhapLai(string password, string confirm)
    {
        if (confirm.Length == 0) return "Vui lòng nhập lại mật khẩu.";
        return confirm != password ? "Mật khẩu nhập lại chưa khớp." : null;
    }
}
