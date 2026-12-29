using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace LVTN_HoangHung.Views.Common.Converters;

// Cùng ý nghĩa trạng thái dùng cùng màu, kể cả mã CSDL và nhãn tiếng Việt.
public sealed class StatusBrushConverter : IValueConverter
{
    public bool IsBackground { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var tone = (value as string)?.Trim().ToUpperInvariant() switch
        {
            "DANG_SU_DUNG" or "DANG_KINH_DOANH" or "ĐANG SỬ DỤNG" or "ĐANG HỢP TÁC" or "ĐANG KINH DOANH"
                or "ĐANG ÁP DỤNG" or "DA_XAC_NHAN" or "XAC_NHAN" or "ĐÃ XÁC NHẬN"
                or "ĐÃ THANH TOÁN" or "DA_TRA" or "ĐÃ TRẢ" or "DA_XU_LY" or "ĐÃ XỬ LÝ"
                or "DA_BAN" or "ĐÃ BÁN" => "Success",
            "DANG_XU_LY" or "ĐANG XỬ LÝ" or "DANG_BAO_HANH" or "ĐANG BẢO HÀNH"
                or "CHƯA THANH TOÁN" or "QUÁ HẠN" or "CHỜ XỬ LÝ" => "Warning",
            "HUY" or "DA_HUY" or "HỦY" or "ĐÃ HỦY" or "HONG" or "HỎNG" => "Danger",
            "SAP_DIEN_RA" or "SẮP DIỄN RA" => "Primary",
            _ => "Neutral"
        };
        var key = tone == "Neutral"
            ? IsBackground ? "NeutralSoftBrush" : "MutedBrush"
            : tone + (IsBackground ? "SoftBrush" : "Brush");
        return Application.Current?.TryFindResource(key) as Brush
            ?? (IsBackground ? Brushes.WhiteSmoke : Brushes.DimGray);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
