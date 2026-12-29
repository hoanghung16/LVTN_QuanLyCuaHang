using System.Globalization;
using System.Windows.Data;

namespace LVTN_HoangHung.Views.Common.Converters;

public sealed class PurchasePaidIndexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is true ? 1 : 0;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is int index && index == 1;
}

public sealed class PurchaseInverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}
