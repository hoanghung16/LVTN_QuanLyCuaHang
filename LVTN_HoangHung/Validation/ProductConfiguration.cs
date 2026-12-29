using LVTN_HoangHung.Models;

namespace LVTN_HoangHung.Validation;

public static class ProductConfiguration
{
    public static bool LaCauHinhDonGian(BIEN_THE_SAN_PHAM value) =>
        value.ma_ram == null && value.ma_dung_luong == null && value.ma_mau == null;

    public static string LayTenCauHinh(string? ram, string? capacity, string? color) =>
        string.IsNullOrWhiteSpace(ram) && string.IsNullOrWhiteSpace(capacity) && string.IsNullOrWhiteSpace(color)
            ? "Không có biến thể" : string.Join(" / ", new[] { ram, capacity, color }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public static string LayTenCauHinh(BIEN_THE_SAN_PHAM value) => LayTenCauHinh(
        value.ma_ramNavigation?.dung_luong_ram, value.ma_dung_luongNavigation?.ten_dung_luong, value.ma_mauNavigation?.ten_mau);
}
