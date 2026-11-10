using System.Collections;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace LVTN_HoangHung.Views.Common.Converters;
// Lấy lỗi đầu tiên của ô nhập, xử lý an toàn khi không có lỗi.
public sealed class ProductValidationMessageConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is IEnumerable errors ? errors.Cast<object>().OfType<ValidationError>().FirstOrDefault()?.ErrorContent?.ToString() ?? "" : "";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
