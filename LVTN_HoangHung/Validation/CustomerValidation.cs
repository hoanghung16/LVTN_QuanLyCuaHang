using LVTN_HoangHung.Items;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace LVTN_HoangHung.Validation;

public static class CustomerValidation
{
    public static string LayChuSo(string value) => new(value.Where(char.IsAsciiDigit).ToArray());
    public static bool CoTheTraCuu(string value) => !string.IsNullOrWhiteSpace(value) && LayLoi(nameof(CustomerItem.Phone), value) == null;

    public static ValidationResult? KiemTraTruong(object? value, ValidationContext context)
    {
        var error = LayLoi(context.MemberName ?? "", value as string ?? "");
        return error == null ? ValidationResult.Success : new ValidationResult(error);
    }

    public static string? KiemTraHopLe(CustomerItem item)
    {
        foreach (var (field, value) in new[]
        {
            (nameof(item.Name), item.Name), (nameof(item.Phone), item.Phone),
            (nameof(item.Email), item.Email), (nameof(item.Address), item.Address), (nameof(item.Notes), item.Notes)
        })
            if (LayLoi(field, value) is { } error) return error;
        return null;
    }

    private static string? LayLoi(string field, string value)
    {
        var text = field == nameof(CustomerItem.Phone)
            ? value.Trim(' ', '\t', '\r', '\n', '\u00A0') : value.Trim();
        return field switch
        {
            nameof(CustomerItem.Name) when text.Length == 0 => "Vui lòng nhập họ và tên khách hàng.",
            nameof(CustomerItem.Name) when value.Length > 150 => "Họ và tên tối đa 150 ký tự.",
            nameof(CustomerItem.Phone) when value.Length > 30 || (text.Length > 0 &&
                (!Regex.IsMatch(text, @"^\+?[0-9 \t\r\n\u00A0().-]+$") || text.Count(char.IsDigit) is < 8 or > 15))
                => "Số điện thoại cần có 8–15 chữ số; có thể dùng +, khoảng trắng, (), dấu chấm hoặc gạch ngang.",
            nameof(CustomerItem.Email) when value.Length > 150 || (text.Length > 0 &&
                (!MailAddress.TryCreate(text, out var mail) || mail.Address != text)) => "Email không hợp lệ hoặc vượt quá 150 ký tự.",
            nameof(CustomerItem.Address) when value.Length > 300 => "Địa chỉ tối đa 300 ký tự.",
            nameof(CustomerItem.Notes) when value.Length > 500 => "Ghi chú tối đa 500 ký tự.",
            _ => null
        };
    }
}
