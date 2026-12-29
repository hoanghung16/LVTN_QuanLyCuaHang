using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;
// Kiểm tra bản chỉnh sửa sản phẩm trước khi lưu.
public static class ProductValidation
{
    public static string? KiemTraHopLe(ProductItem p)
    {
        p.KiemTraHopLe();
        return p.GetErrors().FirstOrDefault()?.ErrorMessage;
    }
}
