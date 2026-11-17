using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Validation;
// Chuẩn hóa số thành GB và nhận diện giá trị trùng với dữ liệu cũ.
public static class SpecificationValidation
{
    public static bool IsNumeric(string kind) => kind is "RAM" or "Dung lượng";
    public static string Input(string kind, string value)
    {
        if (!IsNumeric(kind))
            return value.Trim();
        var match = Regex.Match(value.Trim(), @"^(\d+)\s*(?:GB)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? match.Groups[1].Value : value.Trim();
    }

    public static string Normalize(string kind, string value)
    {
        if (!IsNumeric(kind))
            return value.Trim();
        var input = Input(kind, value);
        if (!Regex.IsMatch(input, @"^[0-9]+$") || !int.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
            throw new InvalidOperationException("Nhập số nguyên lớn hơn 0; ví dụ 8. Đơn vị GB được thêm tự động.");
        return number.ToString(CultureInfo.InvariantCulture) + " GB";
    }

    public static bool Equivalent(string kind, string left, string right)
    {
        try
        {
            return Normalize(kind, left).Equals(Normalize(kind, right), StringComparison.CurrentCultureIgnoreCase);
        }
        catch (InvalidOperationException)
        {
            return left.Trim().Equals(right.Trim(), StringComparison.CurrentCultureIgnoreCase);
        }
    }

    public static ValidationResult? Validate(object? value, ValidationContext context)
    {
        var vm = (SpecificationManagementViewModel)context.ObjectInstance;
        if (string.IsNullOrWhiteSpace(value as string))
            return ValidationResult.Success;
        try
        {
            Normalize(vm.Kind, (string)value!);
            if (vm.Items.Any(item => item.Id != vm.SelectedItem?.Id && Equivalent(vm.Kind, item.Name, (string)value!)))
                return new ValidationResult("Giá trị đã tồn tại.");
            return ValidationResult.Success;
        }
        catch (InvalidOperationException ex)
        {
            return new(ex.Message);
        }
    }
}
