using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class CatalogFieldValidation
{
    public static ValidationResult? KiemTraTruong(object? value, ValidationContext context)
    {
        var text = value as string ?? "";
        var error = context.ObjectInstance switch
        {
            BrandItem item => context.MemberName switch
            {
                nameof(item.Name) => BrandValidation.KiemTraTen(text, item.NameExists?.Invoke(text.Trim()) == true),
                nameof(item.Description) => BrandValidation.KiemTraMoTa(text),
                nameof(item.Status) => BrandValidation.KiemTraTrangThai(text),
                _ => ""
            },
            CategoryItem item => context.MemberName switch
            {
                nameof(item.Name) => CategoryValidation.KiemTraTen(text, item.NameExists?.Invoke(text.Trim()) == true),
                nameof(item.Description) => CategoryValidation.KiemTraMoTa(text),
                nameof(item.Status) => CategoryValidation.KiemTraTrangThai(text),
                _ => ""
            },
            _ => ""
        };
        return error.Length == 0 ? ValidationResult.Success : new ValidationResult(error);
    }
}
