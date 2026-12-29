using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;
// Quy tắc theo trường: giá bán, đường dẫn ảnh và ảnh tùy chọn.
public static class ProductFieldValidation
{
    public static ValidationResult? KiemTraCauHinh(object? value, ValidationContext context) =>
        ((ProductVariantItem)context.ObjectInstance).IsSimple || value is int id && id > 0
            ? ValidationResult.Success : new("Vui lòng chọn đầy đủ RAM, dung lượng và màu sắc.");
    public static bool ThuDocGia(string? value, out decimal price) => decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price) && price >= 0 && price <= 9999999999999999.99m && decimal.Round(price, 2) == price;
    public static ValidationResult? KiemTraGia(object? value, ValidationContext context) => ThuDocGia(value as string, out _) ? ValidationResult.Success : new("Nhập giá từ 0, tối đa 2 số thập phân; ví dụ 17990000 hoặc 17990000.50.");
    public static ValidationResult? KiemTraDuongDanAnh(object? value, ValidationContext context)
    {
        var image = (ProductImageItem)context.ObjectInstance;
        var path = value as string ?? "";
        if (string.IsNullOrWhiteSpace(path))
            return image.PathRequired || !string.IsNullOrWhiteSpace(image.Description) || image.IsCover ? new("Chọn ảnh hoặc nhập đường dẫn ảnh.") : ValidationResult.Success;
        if (path.Trim().Length > 500)
            return new("Đường dẫn ảnh tối đa 500 ký tự.");
        if (path.Any(char.IsControl))
            return new("Đường dẫn ảnh không được chứa ký tự xuống dòng hoặc điều khiển.");
        return ValidationResult.Success;
    }
}
