using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace KnitChartEditor.Models;

/// <summary>
/// 編み図1作品を表すルート要素。
/// 全データの所有者であり、ファイル保存・読み込みの単位。
/// </summary>
public class KnitDocument
{
    /// <summary>レイヤーのコレクション</summary>
    [JsonInclude]
    public ObservableCollection<LayerBase> Layers { get; private set; } = [];

    /// <summary>反復定義のコレクション</summary>
    [JsonInclude]
    public ObservableCollection<Repeat> Repeats { get; private set; } = [];

    /// <summary>
    /// 新規ドキュメントを作成する。既定のレイヤー構成を持つ。
    /// </summary>
    public static KnitDocument CreateNew()
    {
        var doc = new KnitDocument();
        doc.Layers.Add(new ImageLayer("image-layer-1") { ZIndex = 0 });
        doc.Layers.Add(new SymbolLayer("symbol-layer-1") { ZIndex = 10 });
        return doc;
    }
}
