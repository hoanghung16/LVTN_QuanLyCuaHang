namespace LVTN_HoangHung.Validation;

public enum DeviceKind { Unknown, Quantity, Serial }

public static class DeviceCodes
{
    public const int MaxSerialLength = 12;

    public static string ChuanHoa(string raw) => raw.Trim().ToUpperInvariant();

    public static string? LayLoi(string raw, DeviceKind kind, int? serialLength = null, bool allowLegacy = false)
    {
        if (kind == DeviceKind.Unknown) return "Cần kiểm tra danh mục trước khi nhập hoặc bán.";
        if (kind == DeviceKind.Quantity) return "Sản phẩm này chỉ nhập số lượng.";
        // Chỉ cho phép mã dài khi đối chiếu với thiết bị đã lưu trong NVARCHAR(100).
        if (allowLegacy && raw.Length > 100) return "Sê-ri vượt 100 ký tự.";
        if (raw.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format))
            return "Sê-ri chứa ký tự điều khiển hoặc ký tự ẩn.";
        var code = ChuanHoa(raw);
        if (code.Length == 0) return "Sê-ri không được để trống.";
        if (!allowLegacy && code.Length > MaxSerialLength)
            return $"Sê-ri tối đa {MaxSerialLength} ký tự. Đã nhập {code.Length}.";
        if (code.Any(char.IsWhiteSpace)) return "Sê-ri không được chứa khoảng trắng ở giữa.";
        if (!code.Any(char.IsLetterOrDigit)) return "Sê-ri cần có ít nhất một chữ cái hoặc chữ số.";
        if (serialLength.HasValue && code.Length != serialLength)
            return $"Sê-ri cần {serialLength} ký tự. Đã nhập {code.Length}.";
        return null;
    }

    // Kiểm tra toàn bộ nội dung trước khi truy vấn hoặc thay đổi danh sách trên màn hình.
    public static List<string> TachMa(string input, DeviceKind kind, IEnumerable<string>? existing = null, bool allowLegacy = false)
    {
        var (codes, error) = DocDanhSachMa(input, kind, existing, allowLegacy);
        if (error != null) throw new InvalidOperationException(error);
        return codes;
    }

    public static string? LayLoiDanhSachMa(string input, DeviceKind kind) => DocDanhSachMa(input, kind, null, false).Error;

    private static (List<string> Codes, string? Error) DocDanhSachMa(string input, DeviceKind kind, IEnumerable<string>? existing, bool allowLegacy)
    {
        var seen = new HashSet<string>(existing ?? [], StringComparer.OrdinalIgnoreCase);
        var codes = new List<string>();
        var lines = input.Replace("\r\n", "\n").Split('\n', '\r', '\t');
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            if (raw.Length == 0) continue;
            if (LayLoi(raw, kind, allowLegacy: allowLegacy) is { } error)
                return ([], $"Dòng {i + 1}: {error}");
            var code = ChuanHoa(raw);
            if (!seen.Add(code)) return ([], $"Dòng {i + 1}: trùng mã sê-ri {code}.");
            codes.Add(code);
        }
        return (codes, codes.Count == 0 ? "Hãy nhập hoặc quét mã sê-ri." : null);
    }
}
