using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class CatalogFieldValidation
{
    public static ValidationResult? Field(object? value, ValidationContext context)
    {
        var text = value as string ?? "";
        var error = context.ObjectInstance switch
        {
            BrandItem item => context.MemberName switch
            {
                nameof(item.Name) => BrandValidation.Name(text, item.NameExists?.Invoke(text.Trim()) == true),
                nameof(item.Description) => BrandValidation.Description(text),
                nameof(item.Status) => BrandValidation.Status(text),
                _ => ""
            },
            CategoryItem item => context.MemberName switch
            {
                nameof(item.Name) => CategoryValidation.Name(text, item.NameExists?.Invoke(text.Trim()) == true),
                nameof(item.Description) => CategoryValidation.Description(text),
                nameof(item.Status) => CategoryValidation.Status(text),
                _ => ""
            },
            _ => ""
        };
        return error.Length == 0 ? ValidationResult.Success : new ValidationResult(error);
    }
}
