using System.Collections.ObjectModel;
using System.Windows;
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
        SelectedSymbolType = new ReactivePropertySlim<SymbolType>(SymbolType.Chain);
        SymbolDefinitions = new ObservableCollection<SymbolDefinition>(CreateDefaultSymbolDefinitions());

        // Model のレイヤーから ViewModel を生成
        foreach (var layer in _document.Layers)
        {
            Layers.Add(CreateLayerViewModel(layer));
        }
    }

    private const double DefaultSymbolSize = 40.0;

    /// <summary>
    /// 指定された位置に、現在選択中の記号を配置する。
    /// 座標は記号の中心位置として扱われ、キャンバス範囲内に収まるよう補正される。
    /// </summary>
    public void PlaceSymbol(Point center, Size canvasSize)
    {
        // 編集対象のレイヤー（現在は簡易的に最初の記号レイヤーを使用）
        var targetLayerVM = Layers.OfType<SymbolLayerViewModel>().FirstOrDefault();
        if (targetLayerVM == null) return;

        // 記号定義の取得
        var symbolDef = SymbolDefinitions.FirstOrDefault(d => d.SymbolType == SelectedSymbolType.Value);
        if (symbolDef == null) return;

        // 中心座標から左上座標を計算
        double size = DefaultSymbolSize;
        double x = center.X - (size / 2);
        double y = center.Y - (size / 2);

        // キャンバス範囲内に収まるようクランプ
        if (x < 0) x = 0;
        if (y < 0) y = 0;
        if (x + size > canvasSize.Width) x = canvasSize.Width - size;
        if (y + size > canvasSize.Height) y = canvasSize.Height - size;

        // キャンバス自体が記号より小さい場合の安全策
        if (size > canvasSize.Width) x = 0;
        if (size > canvasSize.Height) y = 0;

        var position = new Point(x, y);

        // Model 生成
        var newSymbol = new Symbol(Guid.NewGuid().ToString(), SelectedSymbolType.Value, position)
        {
            Scale = 1.0, // View側でサイズを制御するためスケールは1.0
        };

        // ViewModel 生成して追加
        var newSymbolVM = new SymbolViewModel(newSymbol, symbolDef.ImageSource);
        targetLayerVM.Symbols.Add(newSymbolVM);

        // 注意: 本来は ViewModel の変更を検知して Model に反映する仕組みが必要だが、
        // 現状は簡易的にここで Model にも追加しておく（永続化のため）。
        if (_document.Layers.FirstOrDefault(l => l.Id == targetLayerVM.Id) is SymbolLayer layerModel)
        {
            layerModel.Symbols.Add(newSymbol);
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
    /// 画像リソースを使用。
    /// </summary>
    private static List<SymbolDefinition> CreateDefaultSymbolDefinitions()
    {
        // Pack URI スキームを使用してリソースを参照
        const string BaseUri = "pack://application:,,,/KnitChartEditor;component/Assets/Symbols/";

        return
        [
            new SymbolDefinition(SymbolType.Chain, "くさり編み", $"{BaseUri}くさり編み.png"),
            new SymbolDefinition(SymbolType.SingleCrochet, "細編み", $"{BaseUri}こま編み.png"),
            new SymbolDefinition(SymbolType.HalfDoubleCrochet, "中長編み", $"{BaseUri}中長編み.png"),
            new SymbolDefinition(SymbolType.SlipStitch, "引き抜き編み", $"{BaseUri}引き抜き編み.png"),
            new SymbolDefinition(SymbolType.DoubleCrochet, "長編み", $"{BaseUri}長編み.png"),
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
