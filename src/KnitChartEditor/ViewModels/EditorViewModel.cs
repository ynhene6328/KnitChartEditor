using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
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

    /// <summary>記号の全体スケール（0.1 ~ 3.0）</summary>
    public ReactivePropertySlim<double> GlobalSymbolScale { get; }

    /// <summary>現在選択中の記号</summary>
    public ReactivePropertySlim<SymbolViewModel?> SelectedSymbol { get; }

    /// <summary>複数選択中の記号の一覧</summary>
    public ObservableCollection<SymbolViewModel> SelectedSymbols { get; }

    /// <summary>ビューポートの表示倍率（全体ズーム）</summary>
    public ReactivePropertySlim<double> ViewportScale { get; }

    /// <summary>ビューポートの表示位置オフセット（パン）</summary>
    public ReactivePropertySlim<Point> ViewportOffset { get; }

    public EditorViewModel()
    {
        _document = KnitDocument.CreateNew();

        SelectedTool = new ReactivePropertySlim<EditorTool>(EditorTool.Select);
        SelectedSymbolType = new ReactivePropertySlim<SymbolType>(SymbolType.Chain);
        SymbolDefinitions = new ObservableCollection<SymbolDefinition>(CreateDefaultSymbolDefinitions());
        
        GlobalSymbolScale = new ReactivePropertySlim<double>(1.0);
        SelectedSymbol = new ReactivePropertySlim<SymbolViewModel?>();
        SelectedSymbols = [];

        ViewportScale = new ReactivePropertySlim<double>(1.0);
        ViewportOffset = new ReactivePropertySlim<Point>(new Point(0, 0));

        // Model のレイヤーから ViewModel を生成
        foreach (var layer in _document.Layers)
        {
            Layers.Add(CreateLayerViewModel(layer));
        }
    }

    /// <summary>
    /// 記号を選択状態にする。null の場合は選択解除。
    /// </summary>
    public void SelectSymbol(SymbolViewModel? symbol)
    {
        ClearSelection();
        if (symbol != null)
        {
            AddToSelection(symbol);
        }
    }

    /// <summary>
    /// 選択状態をクリアする。
    /// </summary>
    public void ClearSelection()
    {
        foreach (var symbol in SelectedSymbols)
        {
            symbol.IsSelected.Value = false;
            // オーバーレイ色をリセット
            symbol.DisplayOverlayColor.Value = Colors.Transparent;
        }
        SelectedSymbols.Clear();
        SelectedSymbol.Value = null;
    }

    /// <summary>
    /// 記号を選択状態に追加する。
    /// </summary>
    public void AddToSelection(SymbolViewModel symbol)
    {
        if (SelectedSymbols.Contains(symbol))
            return;

        SelectedSymbols.Add(symbol);
        symbol.IsSelected.Value = true;
        // オーバーレイ色を黄色に設定（選択状態の表現）
        symbol.DisplayOverlayColor.Value = Color.FromArgb(255, 255, 255, 0);
        
        // 最後に選択された記号を SelectedSymbol に設定
        SelectedSymbol.Value = symbol;
    }

    /// <summary>
    /// 記号を選択状態から削除する。
    /// </summary>
    public void RemoveFromSelection(SymbolViewModel symbol)
    {
        if (!SelectedSymbols.Contains(symbol))
            return;

        SelectedSymbols.Remove(symbol);
        symbol.IsSelected.Value = false;
        // オーバーレイ色をリセット
        symbol.DisplayOverlayColor.Value = Colors.Transparent;

        // 削除した記号が SelectedSymbol だった場合は別の記号に変更
        if (SelectedSymbol.Value == symbol)
        {
            SelectedSymbol.Value = SelectedSymbols.Count > 0 ? SelectedSymbols[^1] : null;
        }
    }

    /// <summary>
    /// 記号の選択状態をトグルする（選択されていれば解除、されていなければ追加）。
    /// </summary>
    public void ToggleSelection(SymbolViewModel symbol)
    {
        if (SelectedSymbols.Contains(symbol))
        {
            RemoveFromSelection(symbol);
        }
        else
        {
            AddToSelection(symbol);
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
        // 配置時は GlobalScale を考慮してサイズ計算すべきだが、ここでは基準サイズで計算し
        // 表示時にスケールが適用される形とする。
        // 配置位置のクランプ計算にも GlobalScale を考慮するとより親切だが、一旦基準サイズで行う。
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
            Scale = 1.0, // 個別スケールは初期値1.0
        };

        // ViewModel 生成して追加
        // GlobalSymbolScale を渡す
        var newSymbolVM = new SymbolViewModel(newSymbol, symbolDef.ImageSource, GlobalSymbolScale);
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
    private LayerViewModelBase CreateLayerViewModel(LayerBase layer)
    {
        switch (layer)
        {
            case ImageLayer imageLayer:
                return new ImageLayerViewModel(imageLayer);

            case SymbolLayer symbolLayer:
                var vm = new SymbolLayerViewModel(symbolLayer);
                // 既存の記号を ViewModel 化して追加
                foreach (var s in symbolLayer.Symbols)
                {
                    var def = SymbolDefinitions.FirstOrDefault(d => d.SymbolType == s.SymbolType);
                    var imageSource = def?.ImageSource ?? string.Empty; // 定義が見つからない場合は空（非表示）
                    vm.Symbols.Add(new SymbolViewModel(s, imageSource, GlobalSymbolScale));
                }
                return vm;

            default:
                throw new ArgumentException($"Unknown layer type: {layer.GetType().Name}");
        }
    }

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
        GlobalSymbolScale.Dispose();
        SelectedSymbol.Dispose();
    }
}
