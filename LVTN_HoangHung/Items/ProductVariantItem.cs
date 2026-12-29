using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;
// Bản hiển thị/chỉnh sửa biến thể, gồm kiểm tra cấu hình và giá nhập.
public sealed partial class ProductVariantItem : FormModel
{
    public string? OriginalState { get; set; }
    [ObservableProperty]
    int id = 0;
    [ObservableProperty]
    int productId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(ProductFieldValidation), nameof(ProductFieldValidation.KiemTraCauHinh))]
    int ramId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(ProductFieldValidation), nameof(ProductFieldValidation.KiemTraCauHinh))]
    int capacityId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(ProductFieldValidation), nameof(ProductFieldValidation.KiemTraCauHinh))]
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
    [ObservableProperty]
    bool isSimple;
    public bool HasConfiguration => !IsSimple;
    partial void OnIsSimpleChanged(bool value)
    {
        if (value) { RamId = 0; CapacityId = 0; ColorId = 0; }
        KiemTraHopLe();
        OnPropertyChanged(nameof(HasConfiguration));
    }
    public string Code => $"BT{Id:000}";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(ProductFieldValidation), nameof(ProductFieldValidation.KiemTraGia))]
    string priceInput = "";
}
