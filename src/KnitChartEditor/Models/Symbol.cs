using System.Windows;
using System.Windows.Media;

namespace KnitChartEditor.Models;

/// <summary>
/// 編み図記号の実体を表すモデル。
/// 常に1つの実体として存在し、Repeat からは参照のみされる。
/// </summary>
public class Symbol
{
    /// <summary>一意識別子</summary>
    public string Id { get; private set; }

    /// <summary>記号種別</summary>
    public SymbolType SymbolType { get; set; }

    /// <summary>キャンバス上の位置（中心座標）</summary>
    public Point Position { get; set; }

    /// <summary>描画順序（大きいほど手前に表示）</summary>
    public int ZIndex { get; set; }

    /// <summary>回転角度（度数法）</summary>
    public double Rotation { get; set; }

    /// <summary>水平反転</summary>
    public bool FlipH { get; set; }

    /// <summary>垂直反転</summary>
    public bool FlipV { get; set; }
    /// <summary>色</summary>
    public Color Color { get; set; }

    /// <summary>ローカル色（反復に影響しない個別色。Transparent=未設定）</summary>
    public Color LocalColor { get; set; }

    /// <summary>非表示フラグ（反復要素には引き継がれない）</summary>
    public bool IsHidden { get; set; }

    public Symbol(string id, SymbolType symbolType, Point position)
    {
        Id = id;
        SymbolType = symbolType;
        Position = position;
        Color = Colors.Black;
        LocalColor = Colors.Transparent;
        IsHidden = false;
    }

    // JSONデシリアライズ用
    public Symbol() { Id = string.Empty; Color = Colors.Black; LocalColor = Colors.Transparent; IsHidden = false; }
}
