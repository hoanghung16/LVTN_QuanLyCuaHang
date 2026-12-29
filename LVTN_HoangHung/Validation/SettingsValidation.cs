using System.ComponentModel.DataAnnotations;

namespace LVTN_HoangHung.Validation;

public static class SettingsValidation
{
    public static ValidationResult? KiemTraEmail(object? value, ValidationContext context) =>
        string.IsNullOrWhiteSpace(value as string) || value is string text && text.Length <= 254 && new EmailAddressAttribute().IsValid(text)
            ? ValidationResult.Success : new("Email không hợp lệ hoặc dài quá 254 ký tự.");

    public static ValidationResult? KiemTraSoDienThoai(object? value, ValidationContext context)
    {
        var text = value as string ?? "";
        return text.Length <= 20 && text.Count(char.IsAsciiDigit) is >= 8 and <= 15 &&
            System.Text.RegularExpressions.Regex.IsMatch(text, @"^\+?[0-9][0-9 .()-]*$")
                ? ValidationResult.Success : new("Số điện thoại phải có 8–15 chữ số và dài tối đa 20 ký tự.");
    }

}
