using System.Globalization;
using System.Windows.Data;
using KnitChartEditor.ViewModels;

namespace KnitChartEditor.ViewModels;

/// <summary>
/// LayerViewModelBase を "Symbol" / "Image" / "None" 文字列に変換するコンバーター。
/// ツールバーの表示切替に使用。
/// </summary>
public class LayerTypeConverter : IValueConverter
{
    public static LayerTypeConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            SymbolLayerViewModel => "Symbol",
            ImageLayerViewModel => "Image",
            _ => "None"
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
