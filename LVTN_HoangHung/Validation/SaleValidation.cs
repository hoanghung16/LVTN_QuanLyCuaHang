using System.Globalization;
using System.Text;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class SaleValidation
{
    public static string SearchKey(string value) => new(value.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
        .Select(c => char.ToLowerInvariant(c is 'đ' or 'Đ' ? 'd' : c)).ToArray());

    // Quy tắc hiện tại được xác định theo danh mục, không đoán theo tên sản phẩm.
    public static bool RequiresSerial(string category)
    {
        var key = SearchKey(category);
        return key.Contains("dienthoai") || key.Contains("tainghe");
    }

    public static string NormalizeSerial(string value) => value.Trim().ToUpperInvariant();
    public static string? Serial(string value) => value.Length is < 1 or > 100 || value.Any(char.IsControl)
        ? "Sê-ri phải có 1–100 ký tự và không chứa ký tự điều khiển." : null;

    public static decimal UnitDiscount(decimal price, string type, decimal value) =>
        Math.Clamp(decimal.Round(type == "PHAN_TRAM" ? price * value / 100m : value, 0, MidpointRounding.AwayFromZero), 0, price);

    public static string? Invoice(SaleInvoiceItem invoice)
    {
        if (invoice.Lines.Count == 0) return "Hãy thêm ít nhất một sản phẩm vào hóa đơn.";
        if (invoice.Lines.Select(x => x.VariantId).Distinct().Count() != invoice.Lines.Count)
            return "Mỗi biến thể chỉ được có một dòng hàng.";
        var serials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in invoice.Lines)
        {
            if (line.WarrantyMonths is not (0 or 3 or 6 or 12 or 24))
                return $"{line.Name}: Hãy chọn thời hạn bảo hành (không bảo hành, 3, 6, 12 hoặc 24 tháng).";
            if (line.SkipPromotions && (line.Discount != 0 || line.Promotions.Count != 0))
                return "Đã bỏ khuyến mãi thì dòng hàng phải có tiền giảm bằng 0 và không có chương trình đã chọn.";
            if (line.Quantity is < 1 or > 1000000) return "Số lượng phải từ 1 đến 1.000.000.";
            if (line.Price < 0 || line.Price > 999999999999m || line.Discount < 0 || line.Discount > line.Price * line.Quantity)
                return "Đơn giá hoặc giảm giá không hợp lệ.";
            if (line.Promotions.Select(x => x.Id).Distinct().Count() != line.Promotions.Count)
                return "Một chương trình không được chọn hai lần trên cùng dòng hàng.";
            if (line.Promotions.Any(x => x.Id <= 0 || x.Value <= 0 || x.UnitDiscount < 0 ||
                x.DiscountType is not ("SO_TIEN" or "PHAN_TRAM") || (x.DiscountType == "PHAN_TRAM" && x.Value > 100)))
                return "Chương trình khuyến mãi đã chọn không hợp lệ.";
            if (line.Promotions.Count > 0 && line.Promotions.Sum(x => x.UnitDiscount) * line.Quantity != line.Discount)
                return "Tổng giảm giá không khớp các chương trình đã chọn. Hãy sửa lại dòng hàng.";
            if (line.RequiresSerial && line.Serials.Count != line.Quantity) return $"{line.Name}: số sê-ri phải bằng số lượng bán.";
            if (!line.RequiresSerial && line.Serials.Count > 0) return "Hàng không quản lý sê-ri không được gắn thiết bị.";
            foreach (var serial in line.Serials)
            {
                if (Serial(serial) is { } error) return error;
                if (!serials.Add(NormalizeSerial(serial))) return "Sê-ri bị trùng trong hóa đơn.";
            }
        }
        return invoice.Total > 9999999999999999m ? "Tổng tiền vượt giới hạn lưu trữ." : null;
    }
}
