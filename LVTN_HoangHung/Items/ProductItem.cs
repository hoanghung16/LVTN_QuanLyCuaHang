using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;
public sealed partial class ProductItem : FormModel
{
    public string? OriginalState { get; set; }
    [ObservableProperty]
    int id = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(AllowEmptyStrings = false, ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [MaxLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự.")]
    string name = "";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [MaxLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự.")]
    string description = "";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn thương hiệu.")]
    int brandId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục.")]
    int categoryId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
    [RegularExpression("^(DANG_KINH_DOANH|NGUNG_KINH_DOANH)$", ErrorMessage = "Trạng thái không hợp lệ.")]
    string status = "DANG_KINH_DOANH";
    [ObservableProperty]
    string brandName = "";
    [ObservableProperty]
    string categoryName = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrackingLabel))]
    bool requiresSerial;
    public string TrackingLabel => RequiresSerial ? "Theo sê-ri" : "Theo số lượng";
    // Chỉ dùng khi lập sản phẩm mới, không lưu thành thuộc tính của danh mục.
    [ObservableProperty]
    bool deferInitialVariant;
    [ObservableProperty]
    List<ProductVariantItem> variants = new();
    [ObservableProperty]
    List<ProductImageItem> images = new();
    public string Code => $"SP{Id:000}";
    public long Stock => Variants.Sum(v => (long)v.Stock);
    public string StateLabel => Status == "DANG_KINH_DOANH" ? "Đang kinh doanh" : "Ngừng kinh doanh";
    public string ConfigurationLabel => Variants.Count == 0 ? "Chưa có mã hàng" : ProductConfiguration.LayTenCauHinh(Variants[0].RamName, Variants[0].CapacityName, Variants[0].ColorName) + (Variants.Count > 1 ? $" (+{Variants.Count - 1})" : "");
    public string PriceLabel => Variants.Count == 0 ? "—" : Variants.Min(v => v.Price) == Variants.Max(v => v.Price) ? $"{Variants.Min(v => v.Price):N0} đ" : $"{Variants.Min(v => v.Price):N0} – {Variants.Max(v => v.Price):N0} đ";
}
