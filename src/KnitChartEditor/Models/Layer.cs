using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using System.Windows;

namespace KnitChartEditor.Models;

/// <summary>
/// レイヤーの種別。
/// </summary>
public enum LayerType
{
    Image,
    Symbol,
}

/// <summary>
/// レイヤーの基底クラス。描画順と表示制御を管理する。
/// </summary>
[JsonDerivedType(typeof(ImageLayer), typeDiscriminator: "image")]
[JsonDerivedType(typeof(SymbolLayer), typeDiscriminator: "symbol")]
public abstract class LayerBase
{
    /// <summary>一意識別子</summary>
    [JsonInclude]
    public string Id { get; private set; }

    /// <summary>レイヤー種別</summary>
    public abstract LayerType LayerType { get; }

    /// <summary>表示/非表示</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>描画順（大きいほど手前）</summary>
    public int ZIndex { get; set; }

    protected LayerBase(string id)
    {
        Id = id;
    }

    // JSONデシリアライズ用
    protected LayerBase() { Id = string.Empty; }
}

/// <summary>
/// 下絵画像を表示するためのレイヤー。
/// </summary>
public class ImageLayer : LayerBase
{
    public override LayerType LayerType => LayerType.Image;

    /// <summary>画像ファイルパス（絶対パス）</summary>
    public string? ImagePath { get; set; }

    /// <summary>画像の表示位置</summary>
    public Point Position { get; set; }

    /// <summary>画像のスケール</summary>
    public double Scale { get; set; } = 1.0;

    /// <summary>画像の不透明度（0.0 ～ 1.0）</summary>
    public double Opacity { get; set; } = 0.5;

    public ImageLayer(string id) : base(id) { }

    // JSONデシリアライズ用
    public ImageLayer() { }
}

/// <summary>
/// 編み図記号（Symbol）を保持するレイヤー。
/// </summary>
public class SymbolLayer : LayerBase
{
    public override LayerType LayerType => LayerType.Symbol;

    /// <summary>レイヤーの表示名</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>このレイヤーに属する記号のコレクション</summary>
    [JsonInclude]
    public ObservableCollection<Symbol> Symbols { get; private set; } = [];

    /// <summary>このレイヤーの反復設定（null=未設定）</summary>
    public Repeat? Repeat { get; set; }

    public SymbolLayer(string id) : base(id) { }

    // JSONデシリアライズ用
    public SymbolLayer() { }
}
