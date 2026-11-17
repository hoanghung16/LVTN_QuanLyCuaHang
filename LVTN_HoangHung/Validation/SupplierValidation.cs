using LVTN_HoangHung.Items;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace LVTN_HoangHung.Validation;

// Dùng chung quy tắc khi nhập từng trường và khi lưu ở Repository.
public static class SupplierValidation
{
    public static ValidationResult? Field(object? value, ValidationContext context)
    {
        var error = FieldError((SupplierItem)context.ObjectInstance, context.MemberName ?? "", value as string ?? "");
        return error == null ? ValidationResult.Success : new ValidationResult(error);
    }

    public static string? Validate(SupplierItem item)
    {
        foreach (var (property, value) in new[]
        {
            (nameof(item.Name), item.Name), (nameof(item.Phone), item.Phone),
            (nameof(item.Email), item.Email), (nameof(item.Address), item.Address),
            (nameof(item.Notes), item.Notes), (nameof(item.Status), item.Status)
        })
        {
            if (FieldError(item, property, value ?? "") is { } error)
                return error;
        }
        return null;
    }

    private static string? FieldError(SupplierItem item, string property, string value)
    {
        switch (property)
        {
            case nameof(SupplierItem.Name):
                if (string.IsNullOrWhiteSpace(value))
                    return "Vui lòng nhập tên nhà cung cấp.";
                if (value.Trim().Length > 200)
                    return "Tên nhà cung cấp tối đa 200 ký tự.";
                if (item.NameExists?.Invoke(value.Trim()) == true)
                    return "Tên nhà cung cấp đã tồn tại.";
                break;
            case nameof(SupplierItem.Phone):
                if (value.Length > 30 || (value.Trim().Length > 0 &&
                    (!Regex.IsMatch(value.Trim(), @"^\+?[0-9\s().-]+$") || value.Count(char.IsDigit) is < 8 or > 15)))
                    return "Số điện thoại cần có 8–15 chữ số; có thể dùng +, khoảng trắng, (), dấu chấm hoặc gạch ngang.";
                break;
            case nameof(SupplierItem.Email):
                if (value.Length > 150 || (value.Trim().Length > 0 &&
                    (!MailAddress.TryCreate(value.Trim(), out var address) || address.Address != value.Trim())))
                    return "Email không hợp lệ hoặc vượt quá 150 ký tự.";
                break;
            case nameof(SupplierItem.Address):
                if (value.Length > 300)
                    return "Địa chỉ tối đa 300 ký tự.";
                break;
            case nameof(SupplierItem.Notes):
                if (value.Length > 500)
                    return "Ghi chú tối đa 500 ký tự.";
                break;
            case nameof(SupplierItem.Status):
                if (value != SupplierItem.Active && value != SupplierItem.Inactive)
                    return "Vui lòng chọn trạng thái hợp lệ.";
                break;
        }
        return null;
    }
}
