using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;
// Kiểm tra biến thể và ảnh bằng cùng quy tắc với validation tự động.
public static class ProductManagementValidation
{
    public static string? Variant(ProductVariantItem v, string price)
    {
        v.PriceInput = price;
        v.Validate();
        if (v.HasErrors)
            return v.GetErrors().First().ErrorMessage;
        ProductFieldValidation.TryPrice(price, out var amount);
        v.Price = amount;
        return null;
    }

    public static string? Image(ProductImageItem image)
    {
        image.Validate();
        return image.GetErrors().FirstOrDefault()?.ErrorMessage;
    }
}
