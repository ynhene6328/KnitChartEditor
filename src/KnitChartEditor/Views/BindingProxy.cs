using System.Windows;

namespace KnitChartEditor.Views;

/// <summary>
/// Freezable を利用した DataContext プロキシ。
/// ScaleTransform / RotateTransform 等の Freezable オブジェクトは
/// ビジュアルツリーに所属しないため、通常のバインディングで DataContext を
/// 解決できない。Freezable は Resources に配置しても DataContext を継承するため、
/// このプロキシを経由してバインドすることで問題を回避する。
/// </summary>
public class BindingProxy : Freezable
{
    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(
            nameof(Data),
            typeof(object),
            typeof(BindingProxy),
            new PropertyMetadata(null));

    public object Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new BindingProxy();
}
