using System.Collections.ObjectModel;
using KnitChartEditor.Models;
using Reactive.Bindings;

namespace KnitChartEditor.ViewModels;

/// <summary>
/// 編集ツールの種別。
/// </summary>
public enum EditorTool
{
    /// <summary>選択ツール（移動・選択用）</summary>
    Select,

    /// <summary>配置ツール（記号をキャンバス上に配置）</summary>
    Place,
}

/// <summary>
/// エディタ画面全体の ViewModel。
/// レイヤー、ツール選択、記号種別選択を管理する。
/// </summary>
public class EditorViewModel : IDisposable
{
    private readonly KnitDocument _document;

    /// <summary>レイヤーの ViewModel コレクション</summary>
    public ObservableCollection<LayerViewModelBase> Layers { get; } = [];

    /// <summary>現在選択中のツール</summary>
    public ReactivePropertySlim<EditorTool> SelectedTool { get; }

    /// <summary>配置ツール使用時に選択されている記号種別</summary>
    public ReactivePropertySlim<SymbolType> SelectedSymbolType { get; }

    /// <summary>利用可能な記号定義の一覧（ツールバー表示用）</summary>
    public ObservableCollection<SymbolDefinition> SymbolDefinitions { get; }

    public EditorViewModel()
    {
        _document = KnitDocument.CreateNew();

        SelectedTool = new ReactivePropertySlim<EditorTool>(EditorTool.Select);
        SelectedSymbolType = new ReactivePropertySlim<SymbolType>(SymbolType.Knit);
        SymbolDefinitions = new ObservableCollection<SymbolDefinition>(CreateDefaultSymbolDefinitions());

        // Model のレイヤーから ViewModel を生成
        foreach (var layer in _document.Layers)
        {
            Layers.Add(CreateLayerViewModel(layer));
        }
    }

    /// <summary>
    /// Model の LayerBase から適切な LayerViewModel を生成する。
    /// </summary>
    private static LayerViewModelBase CreateLayerViewModel(LayerBase layer) => layer switch
    {
        ImageLayer imageLayer => new ImageLayerViewModel(imageLayer),
        SymbolLayer symbolLayer => new SymbolLayerViewModel(symbolLayer),
        _ => throw new ArgumentException($"Unknown layer type: {layer.GetType().Name}")
    };

    /// <summary>
    /// 既定の記号定義一覧を生成する。
    /// 簡易的な PathData を使用（将来的にはリソースファイルから読み込み）。
    /// </summary>
    private static List<SymbolDefinition> CreateDefaultSymbolDefinitions()
    {
        return
        [
            new SymbolDefinition(SymbolType.Knit, "表目",
                "M 0,10 L 5,0 L 10,10"),
            new SymbolDefinition(SymbolType.Purl, "裏目",
                "M 0,0 L 10,0 M 0,5 L 10,5 M 0,10 L 10,10"),
            new SymbolDefinition(SymbolType.YarnOver, "かけ目",
                "M 5,0 A 5,5 0 1 1 5,10 A 5,5 0 1 1 5,0"),
            new SymbolDefinition(SymbolType.Knit2Together, "左上2目一度",
                "M 0,10 L 5,0 L 10,10 M 2,5 L 8,5"),
            new SymbolDefinition(SymbolType.SlipSlipKnit, "右上2目一度",
                "M 0,10 L 5,0 L 10,10 M 5,3 L 5,8"),
        ];
    }

    public void Dispose()
    {
        foreach (var layer in Layers)
        {
            layer.Dispose();
        }
        SelectedTool.Dispose();
        SelectedSymbolType.Dispose();
    }
}
