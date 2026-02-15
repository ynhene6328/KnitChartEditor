using System.Globalization;
using System.Windows.Data;

namespace KnitChartEditor.Converters;

/// <summary>
/// 値が null でなければ true、null なら false を返すコンバーター。
/// </summary>
public class NullToBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value != null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
