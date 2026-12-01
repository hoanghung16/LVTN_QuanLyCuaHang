using System.Globalization;
using System.Text;
using LVTN_HoangHung.Models;

namespace LVTN_HoangHung.Validation;

public static class ProductConfiguration
{
    public static bool IsAccessory(string? category)
    {
        var key = new string((category ?? "").Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
            .Select(char.ToLowerInvariant).ToArray());
        return key.Contains("phukien", StringComparison.Ordinal);
    }

    public static bool IsSimple(BIEN_THE_SAN_PHAM value) =>
        value.ma_ram == null && value.ma_dung_luong == null && value.ma_mau == null;

    public static string Label(string? ram, string? capacity, string? color) =>
        string.IsNullOrWhiteSpace(ram) && string.IsNullOrWhiteSpace(capacity) && string.IsNullOrWhiteSpace(color)
            ? "Không có biến thể" : string.Join(" / ", new[] { ram, capacity, color }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public static string Label(BIEN_THE_SAN_PHAM value) => Label(
        value.ma_ramNavigation?.dung_luong_ram, value.ma_dung_luongNavigation?.ten_dung_luong, value.ma_mauNavigation?.ten_mau);
}
