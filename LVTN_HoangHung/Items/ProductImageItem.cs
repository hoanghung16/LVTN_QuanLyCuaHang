using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;
// Thông tin ảnh với đường dẫn bắt buộc theo ngữ cảnh thêm/sửa.
public sealed partial class ProductImageItem : ObservableValidator
{
    [ObservableProperty]
    int id = 0;
    [ObservableProperty]
    int productId = 0;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(ProductFieldValidation), nameof(ProductFieldValidation.ImagePath))]
    string path = "";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [MaxLength(500, ErrorMessage = "Mô tả ảnh tối đa 500 ký tự.")]
    string description = "";
    [ObservableProperty]
    bool isCover = false;
    public string Code => $"ANH{Id:000}";

    public void Validate() => ValidateAllProperties();
    [ObservableProperty]
    bool pathRequired = true;
    partial void OnDescriptionChanged(string value) => ValidateProperty(Path, nameof(Path));
    partial void OnIsCoverChanged(bool value) => ValidateProperty(Path, nameof(Path));
    partial void OnPathRequiredChanged(bool value) => ValidateProperty(Path, nameof(Path));
}
