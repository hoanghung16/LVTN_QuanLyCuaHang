using System.Globalization;
using System.Text.Json;
using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;


public static class CatalogConcurrency
{
    public const string ConflictMessage = "Dữ liệu đã được thay đổi hoặc xóa trên máy khác. Hãy tải lại trước khi tiếp tục.";

    private static readonly Dictionary<Type, string[]> Fields = new()
    {
        [typeof(PHIEU_BAO_HANH)] = ["ma_seri", "ngay_tiep_nhan", "ngay_hen_tra", "ngay_tra", "mo_ta_loi", "noi_dung_xu_ly", "trang_thai", "ghi_chu"],
        [typeof(KHACH_HANG)] = ["ten_kh", "so_dien_thoai", "email", "dia_chi", "ghi_chu"],
        [typeof(THUONG_HIEU)] = ["ten_thuong_hieu", "mo_ta", "trang_thai"],
        [typeof(DANH_MUC)] = ["ten_danh_muc", "mo_ta", "trang_thai"],
        [typeof(SAN_PHAM)] = ["ten_sp", "mo_ta", "thuong_hieu", "ma_danh_muc", "trang_thai", "quan_ly_seri"],
        [typeof(BIEN_THE_SAN_PHAM)] = ["ma_sp", "ma_ram", "ma_dung_luong", "ma_mau", "gia_ban", "trang_thai"],
        [typeof(ANH_SAN_PHAM)] = ["ma_sp", "duong_dan_anh", "mo_ta", "la_anh_dai_dien"],
        [typeof(NHA_CUNG_CAP)] = ["ten_ncc", "so_dien_thoai", "email", "dia_chi", "ghi_chu", "trang_thai"],
        [typeof(RAM)] = ["dung_luong_ram"],
        [typeof(DUNG_LUONG)] = ["ten_dung_luong"],
        [typeof(MAU_SAC)] = ["ten_mau"]
    };

    public static void CauHinhKiemTraDongThoi(ModelBuilder modelBuilder)
    {
        foreach (var (type, fields) in Fields)
            foreach (var field in fields)
                modelBuilder.Entity(type).Property(field).IsConcurrencyToken();
    }

    public static string GhiNhanTrangThai(object entity)
    {
        var type = entity.GetType();
        return JsonSerializer.Serialize(Fields[type].Select(field =>
        {
            var value = type.GetProperty(field)!.GetValue(entity);
            return value switch
            {
                null => null,
                decimal amount => amount.ToString("G29", CultureInfo.InvariantCulture),
                IFormattable formatted => formatted.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
        }).ToArray());
    }

    public static void KiemTraTrangThaiGoc(object entity, string? originalState)
    {
        if (string.IsNullOrEmpty(originalState) || originalState != GhiNhanTrangThai(entity))
            throw new InvalidOperationException(ConflictMessage);
    }
}
