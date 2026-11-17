using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class PurchaseValidation
{
    public const decimal MaxMoney = 9999999999999999.99m;
    public static bool CanChangePayment(PurchaseReceiptItem receipt) => receipt.Id > 0 &&
        receipt.Status is "NHAP" or "DA_XAC_NHAN" or "XAC_NHAN";

    public static string? Payment(PurchaseReceiptItem receipt, string expected)
    {
        if (!CanChangePayment(receipt))
            return "Chỉ cập nhật thanh toán cho phiếu đã lưu và chưa hủy.";
        if (receipt.Fingerprint != expected)
            return "Phiếu đã được thay đổi trên máy khác. Hãy mở lại trước khi cập nhật thanh toán.";
        return null;
    }
    public static string? Line(int quantity, decimal price)
    {
        if (quantity <= 0)
            return "Số lượng phải là số nguyên lớn hơn 0.";
        if (price < 0 || price > MaxMoney || decimal.Round(price, 2) != price)
            return "Đơn giá phải từ 0 đến 9.999.999.999.999.999,99 và tối đa 2 số thập phân.";
        if (quantity * price > MaxMoney)
            return "Thành tiền vượt giới hạn lưu trữ.";
        return null;
    }

    public static string? Receipt(PurchaseReceiptItem receipt, bool confirm)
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
            if (Line(line.Quantity, line.Price) is { } error)
                return error;
        }
        if (receipt.Lines.Sum(x => x.Total) > MaxMoney)
            return "Tổng tiền vượt giới hạn lưu trữ.";
        return null;
    }
}
