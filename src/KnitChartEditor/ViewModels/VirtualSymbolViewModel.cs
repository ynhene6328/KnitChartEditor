using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KnitChartEditor.ViewModels;

/// <summary>
/// 反復表示用の仮想シンボルViewModel。
/// 編集不可であり、描画・表示用のプロパティのみを持つ。
/// </summary>
public class VirtualSymbolViewModel
{
    public Point Position { get; }
    public double Rotation { get; }
    public bool FlipH { get; }
    public bool FlipV { get; }
    public int ZIndex { get; }
    public Color Color { get; }
    public string ImageSource { get; }
    public BitmapImage? CachedImage { get; }

    public VirtualSymbolViewModel(SymbolViewModel source, Point newPos, double additionalRotation, bool isActiveLayer)
    {
        Position = newPos;
        // 元のシンボルの回転に反復角度を加算
        Rotation = source.Rotation.Value + additionalRotation;
        FlipH = source.FlipH.Value;
        FlipV = source.FlipV.Value;
        ZIndex = source.ZIndex.Value - 1; // 実体より少し後ろに配置
        
        var sc = source.SymbolColor.Value;
        if (isActiveLayer)
        {
            // アクティブレイヤー: 半透明にして仮想コピーであることを明示
            Color = System.Windows.Media.Color.FromArgb(128, sc.R, sc.G, sc.B);
        }
        else
        {
            // 非アクティブレイヤー: 元の色そのまま
            Color = sc;
        }
        
        ImageSource = source.ImageSource;
        CachedImage = source.CachedImage;
    }
}
