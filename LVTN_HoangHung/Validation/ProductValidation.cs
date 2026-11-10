using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;
// Kiểm tra bản chỉnh sửa sản phẩm trước khi lưu.
public static class ProductValidation
{
    public static string? Validate(ProductItem p)
    {
        p.Validate();
        return p.GetErrors().FirstOrDefault()?.ErrorMessage;
    }
}
