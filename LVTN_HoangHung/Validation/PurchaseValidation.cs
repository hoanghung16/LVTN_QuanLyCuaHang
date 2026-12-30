using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class PurchaseValidation
{
    public const decimal MaxMoney = 9999999999999999.99m;
    public static bool CoTheDoiTrangThaiThanhToan(int id, string status) =>
        id > 0 && status is "NHAP" or "DA_XAC_NHAN" or "XAC_NHAN";

    public static bool CoTheDoiTrangThaiThanhToan(PurchaseReceiptItem receipt) =>
        CoTheDoiTrangThaiThanhToan(receipt.Id, receipt.Status);

    public static string? KiemTraThanhToan(PurchaseReceiptItem receipt, string expected)
    {
        if (!CoTheDoiTrangThaiThanhToan(receipt))
            return "Chỉ cập nhật thanh toán cho phiếu đã lưu và chưa hủy.";
        if (receipt.Fingerprint != expected)
            return "Phiếu đã được thay đổi trên máy khác. Hãy mở lại trước khi cập nhật thanh toán.";
        return null;
    }
    public static string? KiemTraDongNhap(int quantity, decimal price)
    {
        if (quantity <= 0)
            return "Số lượng phải là số nguyên lớn hơn 0.";
        if (price < 0 || price > MaxMoney || decimal.Round(price, 2) != price)
            return "Đơn giá phải từ 0 đến 9.999.999.999.999.999,99 và tối đa 2 số thập phân.";
        if (quantity * price > MaxMoney)
            return "Thành tiền vượt giới hạn lưu trữ.";
        return null;
    }

    public static List<string> DocMaThietBi(PurchaseLineItem line)
    {
        if (!line.NeedsCodes)
        {
            if (!string.IsNullOrWhiteSpace(line.CodeInput))
                throw new InvalidOperationException("Sản phẩm quản lý theo số lượng không nhận sê-ri.");
            return [];
        }
        if (string.IsNullOrWhiteSpace(line.CodeInput))
            throw new InvalidOperationException($"BT{line.VariantId:D3}: cần nhập {line.Quantity} mã sê-ri.");
        var codes = DeviceCodes.TachMa(line.CodeInput, DeviceKind.Serial);
        if (codes.Count != line.Quantity)
            throw new InvalidOperationException($"BT{line.VariantId:D3}: đã nhập {codes.Count}/{line.Quantity} mã sê-ri.");
        return codes;
    }

    public static void KiemTraMaThietBi(IEnumerable<PurchaseLineItem> lines)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
            foreach (var code in DocMaThietBi(line))
                if (!seen.Add(code)) throw new InvalidOperationException($"BT{line.VariantId:D3}: trùng sê-ri {code} trong phiếu nhập.");
    }

    public static string? KiemTraPhieuNhap(PurchaseReceiptItem receipt, bool confirm)
    {
        if (receipt.SupplierId <= 0)
            return "Vui lòng chọn nhà cung cấp.";
        if (receipt.Date.Date > DateTime.Today)
            return "Ngày nhập không được ở tương lai.";
        if (receipt.Notes.Length > 500)
            return "Ghi chú tối đa 500 ký tự.";
        if (confirm && receipt.Lines.Count == 0)
            return "Không thể xác nhận phiếu nhập rỗng.";
        if (receipt.Lines.GroupBy(x => x.VariantId).Any(x => x.Count() > 1))
            return "Một biến thể chỉ được xuất hiện một lần trong phiếu.";
        foreach (var line in receipt.Lines)
        {
            if (line.VariantId <= 0)
                return "Biến thể không hợp lệ.";
            if (KiemTraDongNhap(line.Quantity, line.Price) is { } error)
                return error;
        }
        if (receipt.Lines.Sum(x => x.Total) > MaxMoney)
            return "Tổng tiền vượt giới hạn lưu trữ.";
        return null;
    }
}
