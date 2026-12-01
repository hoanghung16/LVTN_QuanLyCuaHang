using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LVTN_HoangHung.Views.Common.Converters;

public sealed class LowStockVisibilityConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length == 2 && values[0] is long stock && values[1] is int threshold && stock <= threshold
            ? Visibility.Visible : Visibility.Collapsed;
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
