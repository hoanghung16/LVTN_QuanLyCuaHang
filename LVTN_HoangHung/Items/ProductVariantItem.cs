using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;
// Bản hiển thị/chỉnh sửa biến thể, gồm kiểm tra cấu hình và giá nhập.
public sealed partial class ProductVariantItem : ObservableValidator
{
    [ObservableProperty]
    int id = 0;
    [ObservableProperty]
    int productId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn RAM.")]
    int ramId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn dung lượng.")]
    int capacityId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn màu sắc.")]
    int colorId = 0;
    [ObservableProperty]
    decimal price = 0;
    [ObservableProperty]
    int stock = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
    [RegularExpression("^(DANG_KINH_DOANH|NGUNG_KINH_DOANH)$", ErrorMessage = "Trạng thái không hợp lệ.")]
    string status = "DANG_KINH_DOANH";
    [ObservableProperty]
    string ramName = "";
    [ObservableProperty]
    string capacityName = "";
    [ObservableProperty]
    string colorName = "";
    public string Code => $"BT{Id:000}";

    public void Validate() => ValidateAllProperties();
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(ProductFieldValidation), nameof(ProductFieldValidation.Price))]
    string priceInput = "";
}
