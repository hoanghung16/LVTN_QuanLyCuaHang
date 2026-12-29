using static LVTN_HoangHung.Items.SalePayment;
using static LVTN_HoangHung.Items.SaleInvoiceItem;

namespace LVTN_HoangHung.Items;

public sealed record PaymentItem(string Method, decimal Amount, string State, string? Reference = null,
    int? CompanyId = null, string? Note = null, int Id = 0,
    string? Company = null, DateTime? Time = null)
{
    public const string Waiting = "CHO_XAC_NHAN", Success = "THANH_CONG", Failed = "THAT_BAI", Cancelled = "DA_HUY";
    public bool Pending => State == Waiting;
    public bool IsBank => Method is Transfer or Qr;
    public bool CanReject => Pending && IsBank;
    public string StateText => State switch
    {
        Success => "Thành công", Waiting => "Chờ xác nhận", Failed => "Thất bại", _ => "Đã hủy"
    };
    public string Title => $"{LayTenPhuongThuc(Method)} · {DinhDangTien(Amount)}" +
        (Company == null ? "" : $" · {Company}") + (Reference == null ? "" : $" · {Reference}");
    public string Detail => $"{Title} · {StateText}" + (Time == null ? "" : $" · {Time:dd/MM/yyyy HH:mm}") +
        (string.IsNullOrEmpty(Note) ? "" : $" · {Note}");

    public static string? KiemTraHopLe(IReadOnlyList<PaymentItem> rows, decimal due)
    {
        if (rows.Count == 0 && due > 0) return "Hãy thêm khoản thanh toán.";
        var references = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row.Amount <= 0 || row.Amount > 9999999999999999.99m || decimal.Round(row.Amount, 2) != row.Amount)
                return "Mỗi khoản phải lớn hơn 0 và có tối đa hai chữ số thập phân.";
            if (row.Id != 0 || row.State is not (Success or Waiting) || row.Note?.Length > 600)
                return "Thông tin giao dịch không hợp lệ.";
            if (row.Method == Finance)
            {
                if (row.CompanyId is not > 0 || !row.Pending)
                    return "Chọn công ty tài chính và ghi khoản tài trợ ở trạng thái chờ xác nhận.";
            }
            else if (row.CompanyId != null || (!row.IsBank && (row.Method != Cash || row.Pending)))
                return "Phương thức hoặc thông tin công ty không hợp lệ.";
            if (row.IsBank)
            {
                if (!MaHopLe(row.Reference, 80)) return "Nhập mã đối chiếu từ 1 đến 80 ký tự.";
                if (!references.Add(row.Reference!)) return "Mã giao dịch ngân hàng bị trùng giữa các khoản thanh toán.";
            }
            else if (row.Reference != null) return "Chỉ nhập mã giao dịch ngân hàng khi chuyển khoản.";
        }
        if (rows.Count(r => r.Method == Finance) > 1) return "Mỗi hóa đơn chỉ có một khoản tài trợ.";
        if (rows.Any(x => x.Method == Finance) && rows.Any(x => x.IsBank && x.Pending))
            return "Phải nhận đủ phần trả trước khi giao máy trả góp.";
        if (rows.Sum(x => x.Amount) != due) return "Tổng các khoản phải bằng số cần thanh toán.";
        return null;
    }

    public static bool MaHopLe(string? code, int max) =>
        !string.IsNullOrWhiteSpace(code) && code.Length <= max && !code.Any(char.IsWhiteSpace) && !code.Any(char.IsControl);

    public static string TomTatThanhToan(IEnumerable<PaymentItem> rows, decimal total)
    {
        var received = rows.Where(x => x.State == Success).Sum(x => x.Amount);
        var waiting = rows.Where(x => x.Pending).Sum(x => x.Amount);
        return $"Đã nhận {DinhDangTien(received)}   ·   Chờ {DinhDangTien(waiting)}   ·   Còn thiếu {DinhDangTien(total - received)}";
    }
}
