using System.Globalization;
using System.Windows.Data;

namespace UP02_01_MM;

internal class Value2Converter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double intValue)
        {
            return intValue / 2.0;
        }
        return value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
