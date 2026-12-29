using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;
// Kiểm tra biến thể và ảnh bằng cùng quy tắc với validation tự động.
public static class ProductManagementValidation
{
    public static string? KiemTraBienThe(ProductVariantItem v, string price)
    {
        v.PriceInput = price;
        v.KiemTraHopLe();
        if (v.HasErrors)
            return v.GetErrors().First().ErrorMessage;
        ProductFieldValidation.ThuDocGia(price, out var amount);
        v.Price = amount;
        return null;
    }

    public static string? KiemTraAnh(ProductImageItem image)
    {
        image.KiemTraHopLe();
        return image.GetErrors().FirstOrDefault()?.ErrorMessage;
    }
}
