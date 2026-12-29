using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class PromotionValidation
{
    // Dấu chấm phân cách hàng nghìn, dấu phẩy phân cách phần thập phân.
    public static bool ThuDocGiaTri(string text, out decimal amount) => decimal.TryParse(text.Trim(),
        NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint,
        CultureInfo.GetCultureInfo("vi-VN"), out amount);
    public static ValidationResult? KiemTraTruong(object? value, ValidationContext context)
    {
        var item = (PromotionItem)context.ObjectInstance;
        var error = LayLoi(item, context.MemberName ?? "");
        return error == null ? ValidationResult.Success : new ValidationResult(error);
    }
    public static string? KiemTraHopLe(PromotionItem item)
    {
        foreach (var field in new[] { nameof(item.Name), nameof(item.StartDate), nameof(item.EndDate), nameof(item.PromotionKind), nameof(item.SpecialType), nameof(item.DiscountType), nameof(item.ValueText), nameof(item.Description), nameof(item.Notes) })
            if (LayLoi(item, field) is { } error) return error;
        return null;
    }
    private static string? LayLoi(PromotionItem x, string field) => field switch
    {
        nameof(x.Name) when string.IsNullOrWhiteSpace(x.Name) => "Vui lòng nhập tên chương trình.",
        nameof(x.Name) when x.Name.Length > 200 => "Tên chương trình tối đa 200 ký tự.",
        nameof(x.StartDate) when x.StartDate == null => "Vui lòng chọn ngày bắt đầu.",
        nameof(x.EndDate) when x.EndDate == null => "Vui lòng chọn ngày kết thúc.",
        nameof(x.EndDate) when x.EndDate?.Date < x.StartDate?.Date => "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.",
        nameof(x.DiscountType) when x.DiscountType is not ("PHAN_TRAM" or "SO_TIEN") => "Vui lòng chọn loại giảm.",
        nameof(x.PromotionKind) when x.PromotionKind is not ("PHAN_TRAM" or "SO_TIEN" or "DAC_BIET") => "Vui lòng chọn loại giảm.",
        nameof(x.ValueText) when !ThuDocGiaTri(x.ValueText, out var n) || n <= 0 || n > 9999999999999999.99m || decimal.Round(n, 2) != n => "Giá trị giảm phải lớn hơn 0, tối đa 16 chữ số nguyên và 2 chữ số thập phân.",
        nameof(x.ValueText) when x.DiscountType == "PHAN_TRAM" && x.Value > 100 => "Phần trăm giảm không được vượt quá 100%.",
        nameof(x.Description) when x.Description.Length > 500 => "Mô tả tối đa 500 ký tự.",
        nameof(x.Notes) when PromotionAudienceCodec.MaHoa(x.Audience, x.Notes, x.ApplyToAllProducts).Length > 500
            => "Ghi chú quá dài. Hãy rút gọn để lưu cùng loại ưu đãi và phạm vi áp dụng.",
        _ => null
    };
}
