using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using System.Text.Json;
using System.Text.Json.Serialization;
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

    /// <summary>反復設定ツール（中心点や領域の編集）</summary>
    Repeat,

    /// <summary>背景調整ツール（背景画像の移動・オフセット調整）</summary>
    AdjustBackground,
}

/// <summary>
/// エディタ画面全体の ViewModel。
/// レイヤー、ツール選択、記号種別選択を管理する。
/// </summary>
public class EditorViewModel : IDisposable
{
    private KnitDocument _document;

    /// <summary>レイヤーの ViewModel コレクション</summary>
    public ObservableCollection<LayerViewModelBase> Layers { get; } = [];

    /// <summary>現在選択中のツール</summary>
    public ReactivePropertySlim<EditorTool> SelectedTool { get; }

    /// <summary>配置ツール使用時に選択されている記号種別</summary>
    public ReactivePropertySlim<SymbolType> SelectedSymbolType { get; }

    /// <summary>利用可能な記号定義の一覧（ツールバー表示用）</summary>
    public ObservableCollection<SymbolDefinition> SymbolDefinitions { get; }

    /// <summary>背景画像のスケール（UIスライダーとのバインディング用）</summary>
    public ReactivePropertySlim<double> BackgroundImageScale { get; }

    /// <summary>現在選択中の記号</summary>
    public ReactivePropertySlim<SymbolViewModel?> SelectedSymbol { get; }

    /// <summary>複数選択中の記号の一覧</summary>
    public ObservableCollection<SymbolViewModel> SelectedSymbols { get; }

    /// <summary>ビューポートの表示倍率（全体ズーム）</summary>
    public ReactivePropertySlim<double> ViewportScale { get; }

    /// <summary>ビューポートの表示位置オフセット（パン）</summary>
    public ReactivePropertySlim<Point> ViewportOffset { get; }

    /// <summary>反復定義のコレクション（全レイヤーのRepeatを集約、描画用）</summary>
    public ObservableCollection<RepeatViewModel> Repeats { get; } = [];

    /// <summary>現在アクティブな（編集対象の）反復設定</summary>
    public ReactivePropertySlim<RepeatViewModel?> ActiveRepeat { get; }

    /// <summary>現在アクティブな（編集対象の）記号レイヤー</summary>
    public ReactivePropertySlim<SymbolLayerViewModel?> ActiveLayer { get; }

    /// <summary>画像エクスポート中かどうか</summary>
    public ReactivePropertySlim<bool> IsExporting { get; }

    /// <summary>現在選択中のレイヤー（画像レイヤー含む）</summary>
    public ReactivePropertySlim<LayerViewModelBase?> SelectedLayerContext { get; }

    /// <summary>右パネルに表示するプロパティのコンテキスト（SymbolViewModel / RepeatViewModel / ImageLayerViewModel / null）</summary>
    public ReactivePropertySlim<object?> PropertiesContext { get; }

    public EditorViewModel()
    {
        _document = KnitDocument.CreateNew();

        SelectedTool = new ReactivePropertySlim<EditorTool>(EditorTool.Select);
        SelectedSymbolType = new ReactivePropertySlim<SymbolType>(SymbolType.Chain);
        SymbolDefinitions = new ObservableCollection<SymbolDefinition>(CreateDefaultSymbolDefinitions());
        
        SelectedSymbol = new ReactivePropertySlim<SymbolViewModel?>();
        SelectedSymbols = [];
        ActiveRepeat = new ReactivePropertySlim<RepeatViewModel?>();
        ActiveLayer = new ReactivePropertySlim<SymbolLayerViewModel?>();
        IsExporting = new ReactivePropertySlim<bool>(false);

        ViewportScale = new ReactivePropertySlim<double>(1.0);
        ViewportOffset = new ReactivePropertySlim<Point>(new Point(0, 0));
        BackgroundImageScale = new ReactivePropertySlim<double>(1.0);
        SelectedLayerContext = new ReactivePropertySlim<LayerViewModelBase?>();
        PropertiesContext = new ReactivePropertySlim<object?>();

        // 背景スケールがUIで変更されたら、画像レイヤーに反映する
        BackgroundImageScale.Subscribe(newScale =>
        {
            var imageLayer = Layers.OfType<ImageLayerViewModel>().FirstOrDefault();
            if (imageLayer != null)
            {
                var oldScale = imageLayer.Scale.Value;
                if (oldScale == newScale || oldScale <= 0) return;

                // 選択されたシンボルがあれば、それを基準に縮尺変更を行う
                if (SelectedSymbol.Value != null)
                {
                    var center = SelectedSymbol.Value.Position.Value;
                    var imgPos = imageLayer.Position.Value;

                    // シンボル中心から画像原点へのベクトル（画像ローカル座標系・スケール適用前ベース）
                    // 拡大率の変化によるシフト量を計算
                    double ratio = newScale / oldScale;
                    
                    double newX = center.X - (center.X - imgPos.X) * ratio;
                    double newY = center.Y - (center.Y - imgPos.Y) * ratio;

                    imageLayer.Position.Value = new Point(newX, newY);
                }

                imageLayer.Scale.Value = newScale;
            }
        });

        // 選択状態の変化を購読してPropertiesContextを自動切替
        SelectedSymbol.Subscribe(_ => UpdatePropertiesContext());
        ActiveRepeat.Subscribe(_ => UpdatePropertiesContext());
        SelectedLayerContext.Subscribe(_ => UpdatePropertiesContext());

        InitializeFromDocument();
    }

    /// <summary>
    /// 選択状態に応じてPropertiesContextを更新する。
    /// 優先度: SelectedSymbol > ActiveRepeat > ImageLayerVM > null
    /// </summary>
    private void UpdatePropertiesContext()
    {
        if (SelectedSymbol.Value != null && SelectedSymbols.Count == 1)
        {
            PropertiesContext.Value = SelectedSymbol.Value;
        }
        else if (ActiveRepeat.Value != null)
        {
            PropertiesContext.Value = ActiveRepeat.Value;
        }
        else if (SelectedLayerContext.Value is ImageLayerViewModel imageLayer)
        {
            PropertiesContext.Value = imageLayer;
        }
        else
        {
            PropertiesContext.Value = null;
        }
    }

    private void InitializeFromDocument()
    {
        // 既存のコレクションをクリア
        foreach (var layer in Layers) layer.Dispose();
        Layers.Clear();
        foreach (var repeat in Repeats) repeat.Dispose();
        Repeats.Clear();
        ClearSelection();
        ActiveLayer.Value = null;

        // Model のレイヤーから ViewModel を生成
        foreach (var layer in _document.Layers)
        {
            var layerVM = CreateLayerViewModel(layer);
            Layers.Add(layerVM);

            // SymbolLayer の場合、レイヤーまたはモデルに Repeat があれば初期化
            if (layerVM is SymbolLayerViewModel symbolLayerVM && layer is SymbolLayer symbolLayer)
            {
                if (symbolLayer.Repeat != null)
                {
                    var repeatVM = new RepeatViewModel(symbolLayer.Repeat, () => symbolLayerVM.Symbols);
                    symbolLayerVM.Repeat.Value = repeatVM;
                    Repeats.Add(repeatVM);
                }
            }
        }

        // 背景スケールの初期値を画像レイヤーから取得して同期
        var initialImageLayer = Layers.OfType<ImageLayerViewModel>().FirstOrDefault();
        if (initialImageLayer != null)
        {
            BackgroundImageScale.Value = initialImageLayer.Scale.Value;
        }

        // 最初のシンボルレイヤーをアクティブに
        var firstSymbolLayer = Layers.OfType<SymbolLayerViewModel>().FirstOrDefault();
        if (firstSymbolLayer != null)
        {
            SetActiveLayer(firstSymbolLayer);
        }
        
        RequestUpdateRepeats();
    }

    /// <summary>
    /// 現在のドキュメントをJSONファイルとして保存する
    /// </summary>
    public void SaveDocument(string filePath)
    {
        // 選択状態などを一旦ViewModelからModelへ同期させる必要がある場合はここで実行する
        foreach (var layerVM in Layers.OfType<SymbolLayerViewModel>())
        {
            foreach (var symbolVM in layerVM.Symbols)
            {
                symbolVM.SyncToModel();
            }
        }

        var options = new JsonSerializerOptions { WriteIndented = true };
        string json = JsonSerializer.Serialize(_document, options);
        System.IO.File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// JSONファイルからドキュメントを読み込む
    /// </summary>
    public void LoadDocument(string filePath)
    {
        string json = System.IO.File.ReadAllText(filePath);
        var loadedDoc = JsonSerializer.Deserialize<KnitDocument>(json);
        if (loadedDoc != null)
        {
            _document = loadedDoc;
            InitializeFromDocument();
        }
    }

    private IEnumerable<SymbolViewModel> GetSymbolsForLayer(SymbolLayerViewModel layerVM)
    {
        return layerVM.Symbols;
    }

    /// <summary>
    /// 全ての反復定義に対して、仮想シンボルの再生成を要求する。
    /// （記号の追加、移動、削除時などに呼ばれる）
    /// </summary>
    public void RequestUpdateRepeats()
    {
        foreach (var layer in Layers.OfType<SymbolLayerViewModel>())
        {
            if (layer.Repeat.Value != null)
            {
                layer.Repeat.Value.UpdateVirtualSymbols(layer.IsActive.Value);
            }
        }
    }

    /// <summary>
    /// 指定位置を中心に新しい円形反復を追加する
    /// </summary>
    public void AddRepeat(Point center)
    {
        var activeLayer = ActiveLayer.Value;
        if (activeLayer == null) return;

        // 既に反復が設定されている場合は中心点のみ更新
        if (activeLayer.Repeat.Value != null)
        {
            activeLayer.Repeat.Value.Center.Value = center;
            activeLayer.Repeat.Value.UpdateVirtualSymbols();
            return;
        }

        var repeatModel = new Repeat(Guid.NewGuid().ToString(), RepeatType.CircularSector);
        repeatModel.Source.Region = new AnnularSectorRegion
        {
            Center = center,
            StartAngle = 0,
            SweepAngle = 30,
            InnerRadius = 0,
            OuterRadius = 1000
        };

        // Modelに設定
        var layerModel = _document.Layers.FirstOrDefault(l => l.Id == activeLayer.Id) as SymbolLayer;
        if (layerModel != null)
        {
            layerModel.Repeat = repeatModel;
        }

        // ViewModelに設定
        var repeatViewModel = new RepeatViewModel(repeatModel, () => activeLayer.Symbols, activeLayer.IsActive.Value);
        activeLayer.Repeat.Value = repeatViewModel;
        Repeats.Add(repeatViewModel);
        repeatViewModel.UpdateVirtualSymbols(activeLayer.IsActive.Value);
        
        ActiveRepeat.Value = repeatViewModel;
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
    public bool AddToSelection(SymbolViewModel symbol)
    {
        if (SelectedSymbols.Contains(symbol))
            return false;

        SelectedSymbols.Add(symbol);
        symbol.IsSelected.Value = true;
        // オーバーレイ色を黄色に設定（選択状態の表現）
        symbol.DisplayOverlayColor.Value = Color.FromArgb(255, 255, 255, 0);
        
        // 最後に選択された記号を SelectedSymbol に設定
        SelectedSymbol.Value = symbol;
        return true;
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
        // 編集対象のレイヤー（アクティブレイヤー）
        var targetLayerVM = ActiveLayer.Value;
        if (targetLayerVM == null) return;

        // 記号定義の取得
        var symbolDef = SymbolDefinitions.FirstOrDefault(d => d.SymbolType == SelectedSymbolType.Value);
        if (symbolDef == null) return;

        // 中心座標をそのまま Position とする
        double x = center.X;
        double y = center.Y;

        // キャンバス範囲内に収まるようクランプ
        if (x < 0) x = 0;
        if (y < 0) y = 0;
        if (x > canvasSize.Width) x = canvasSize.Width;
        if (y > canvasSize.Height) y = canvasSize.Height;

        var position = new Point(x, y);

        // Model 生成
        var newSymbol = new Symbol(Guid.NewGuid().ToString(), SelectedSymbolType.Value, position);

        // ViewModel 生成して追加
        var newSymbolVM = new SymbolViewModel(newSymbol, symbolDef.ImageSource,
            symbolDef.CachedImage, symbolDef.CachedHitTestBitmap);
        targetLayerVM.Symbols.Add(newSymbolVM);

        // 注意: 本来は ViewModel の変更を検知して Model に反映する仕組みが必要だが、
        // 現状は簡易的にここで Model にも追加しておく（永続化のため）。
        if (_document.Layers.FirstOrDefault(l => l.Id == targetLayerVM.Id) is SymbolLayer layerModel)
        {
            layerModel.Symbols.Add(newSymbol);
        }

        RequestUpdateRepeats();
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
                    var imageSource = def?.ImageSource ?? string.Empty;
                    vm.Symbols.Add(new SymbolViewModel(s, imageSource,
                        def?.CachedImage, def?.CachedHitTestBitmap));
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
            new SymbolDefinition(SymbolType.Cluster3DC, "玉編み長編み3目", $"{BaseUri}玉編み長編み3目.png"),
            new SymbolDefinition(SymbolType.Cluster4DC, "玉編み長編み4目", $"{BaseUri}玉編み長編み4目.png"),
        ];
    }

    /// <summary>
    /// 選択中の記号をクリップボードにコピーする。
    /// </summary>
    public void CopySelectedSymbols()
    {
        if (SelectedSymbols.Count == 0)
            return;

        // コピー対象のシンボルデータを収集
        var symbolDataList = new List<SymbolClipboardData>();
        foreach (var symbol in SelectedSymbols)
        {
            symbolDataList.Add(new SymbolClipboardData
            {
                SymbolType = symbol.SymbolType,
                Position = symbol.Position.Value,
                Rotation = symbol.Rotation.Value,
                FlipH = symbol.FlipH.Value,
                FlipV = symbol.FlipV.Value,
                SymbolColor = symbol.SymbolColor.Value,
                LocalColor = symbol.LocalColor.Value,
                IsHidden = symbol.IsHidden.Value,
            });
        }

        // JSON形式でシリアライズ
        var options = new JsonSerializerOptions { WriteIndented = false };
        var json = JsonSerializer.Serialize(symbolDataList, options);

        // クリップボードに設定（WPF標準）
        System.Windows.Clipboard.SetText(json);
    }

    /// <summary>
    /// クリップボードからシンボルを貼り付ける。
    /// Ctrl+V後は、コピー元のシンボルは_draggingSymbolsから削除され、
    /// 貼り付けられたシンボルが_draggingSymbolsに追加される。
    /// </summary>
    public List<SymbolViewModel> PasteSymbols(double offsetX = 10, double offsetY = 10)
    {
        var pastedSymbols = new List<SymbolViewModel>();

        try
        {
            string json = System.Windows.Clipboard.GetText();
            if (string.IsNullOrEmpty(json))
                return pastedSymbols;

            // JSONをデシリアライズ
            var symbolDataList = JsonSerializer.Deserialize<List<SymbolClipboardData>>(json);
            if (symbolDataList == null || symbolDataList.Count == 0)
                return pastedSymbols;

            // 編集対象のレイヤー
            var targetLayerVM = ActiveLayer.Value;
            if (targetLayerVM == null)
                return pastedSymbols;

            // シンボル定義の取得用ロジック
            var layerModel = _document.Layers.FirstOrDefault(l => l.Id == targetLayerVM.Id) as SymbolLayer;
            if (layerModel == null)
                return pastedSymbols;

            // シンボルを貼り付ける
            foreach (var symbolData in symbolDataList)
            {
                // クリップボードの位置から少しオフセットして配置（重ならないように）
                var newPosition = new Point(symbolData.Position.X + offsetX, symbolData.Position.Y + offsetY);

                // Model を生成
                var newSymbol = new Symbol(
                    Guid.NewGuid().ToString(),
                    symbolData.SymbolType,
                    newPosition)
                {
                    Rotation = symbolData.Rotation,
                    FlipH = symbolData.FlipH,
                    FlipV = symbolData.FlipV,
                    Color = symbolData.SymbolColor,
                    LocalColor = symbolData.LocalColor,
                    IsHidden = symbolData.IsHidden,
                };

                // ViewModel を生成
                var symbolDef = SymbolDefinitions.FirstOrDefault(d => d.SymbolType == symbolData.SymbolType);
                var imageSource = symbolDef?.ImageSource ?? string.Empty;
                var newSymbolVM = new SymbolViewModel(newSymbol, imageSource,
                    symbolDef?.CachedImage, symbolDef?.CachedHitTestBitmap);

                // コレクションに追加
                targetLayerVM.Symbols.Add(newSymbolVM);
                layerModel.Symbols.Add(newSymbol);

                pastedSymbols.Add(newSymbolVM);
            }
        }
        catch
        {
            // クリップボード形式が異なる場合など、エラーは無視
        }

        if (pastedSymbols.Count > 0)
        {
            RequestUpdateRepeats();
        }

        return pastedSymbols;
    }

    /// <summary>
    /// 選択中の記号を削除する。
    /// </summary>
    public void DeleteSelectedSymbols()
    {
        if (SelectedSymbols.Count == 0)
            return;

        // 削除対象のシンボルをコピー（イテレーション中の削除を避けるため）
        var symbolsToDelete = SelectedSymbols.ToList();

        foreach (var symbol in symbolsToDelete)
        {
            // すべてのレイヤーからシンボルを削除
            foreach (var layer in Layers.OfType<SymbolLayerViewModel>())
            {
                if (layer.Symbols.Contains(symbol))
                {
                    layer.Symbols.Remove(symbol);
                    symbol.Dispose();

                    // Model からも削除
                    if (_document.Layers.FirstOrDefault(l => l.Id == layer.Id) is SymbolLayer layerModel)
                    {
                        var modelToRemove = layerModel.Symbols.FirstOrDefault(s => s.Id == symbol.Id);
                        if (modelToRemove != null)
                        {
                            layerModel.Symbols.Remove(modelToRemove);
                        }
                    }

                    break;
                }
            }
        }

        // 選択状態をクリア
        ClearSelection();

        RequestUpdateRepeats();
    }

    /// <summary>
    /// 選択中の記号の基本色を変更する（反復コピーにも反映）。
    /// </summary>
    public void ChangeSelectedSymbolsColor(Color color)
    {
        foreach (var symbol in SelectedSymbols)
        {
            symbol.SymbolColor.Value = color;
            symbol.SyncToModel();
        }
        RequestUpdateRepeats();
    }

    /// <summary>
    /// 選択中の記号のローカル色を変更する（反復コピーには影響しない）。
    /// </summary>
    public void ChangeSelectedSymbolsLocalColor(Color color)
    {
        foreach (var symbol in SelectedSymbols)
        {
            symbol.LocalColor.Value = color;
            symbol.SyncToModel();
        }
    }

    /// <summary>
    /// 選択中の記号の非表示状態をトグルする。
    /// </summary>
    public void ToggleSelectedSymbolsHidden()
    {
        foreach (var symbol in SelectedSymbols)
        {
            symbol.IsHidden.Value = !symbol.IsHidden.Value;
            symbol.SyncToModel();
        }
    }

    /// <summary>
    /// 新しい記号レイヤーを追加する。
    /// </summary>
    public SymbolLayerViewModel AddSymbolLayer()
    {
        int layerCount = Layers.OfType<SymbolLayerViewModel>().Count();
        var layerId = $"symbol-layer-{Guid.NewGuid().ToString()[..8]}";
        var displayName = $"レイヤー{layerCount + 1}";
        var layerModel = new SymbolLayer(layerId)
        {
            ZIndex = 10 + layerCount * 10,
            DisplayName = displayName
        };
        _document.Layers.Add(layerModel);

        var layerVM = new SymbolLayerViewModel(layerModel);
        Layers.Add(layerVM);

        // 新しいレイヤーをアクティブに
        SetActiveLayer(layerVM);

        return layerVM;
    }

    /// <summary>
    /// 指定の記号レイヤーを削除する。
    /// </summary>
    public void RemoveSymbolLayer(SymbolLayerViewModel layerVM)
    {
        if (Layers.OfType<SymbolLayerViewModel>().Count() <= 1)
            return; // 最後の1つは削除不可

        // このレイヤーのRepeatをRepeatsから削除
        if (layerVM.Repeat.Value != null)
        {
            Repeats.Remove(layerVM.Repeat.Value);
        }

        // 選択状態をクリア
        ClearSelection();

        // ViewModelとModelから削除
        Layers.Remove(layerVM);
        var layerModel = _document.Layers.FirstOrDefault(l => l.Id == layerVM.Id);
        if (layerModel != null)
        {
            _document.Layers.Remove(layerModel);
        }
        layerVM.Dispose();

        // アクティブレイヤーを切り替え
        var nextLayer = Layers.OfType<SymbolLayerViewModel>().FirstOrDefault();
        SetActiveLayer(nextLayer);

        RequestUpdateRepeats();
    }

    /// <summary>
    /// アクティブレイヤーを切り替える。
    /// </summary>
    public void SetActiveLayer(SymbolLayerViewModel? layerVM)
    {
        // 全レイヤーのIsActiveを更新
        foreach (var layer in Layers.OfType<SymbolLayerViewModel>())
        {
            layer.IsActive.Value = (layer == layerVM);
        }

        ActiveLayer.Value = layerVM;
        ActiveRepeat.Value = layerVM?.Repeat.Value;

        // SelectedLayerContextも更新（この値はImageLayerViewModelでも設定される）
        // ※ SetActiveLayerは常にSymbolLayerViewModelから呼ばれる
        SelectedLayerContext.Value = layerVM;

        // アクティブレイヤーは必ず表示対象
        if (layerVM != null && !layerVM.IsVisible.Value)
        {
            layerVM.IsVisible.Value = true;
        }

        // 反復色を再生成（アクティブ状態が変わるため）
        RequestUpdateRepeats();
    }

    public void Dispose()
    {
        foreach (var layer in Layers)
        {
            layer.Dispose();
        }
        SelectedTool.Dispose();
        SelectedSymbolType.Dispose();
        SelectedSymbol.Dispose();
        ActiveRepeat.Dispose();
        ActiveLayer.Dispose();
        SelectedLayerContext.Dispose();
        PropertiesContext.Dispose();
        IsExporting.Dispose();
        BackgroundImageScale.Dispose();
    }
}

/// <summary>
/// クリップボードに保存するシンボルのデータ構造。
/// </summary>
internal class SymbolClipboardData
{
    [JsonPropertyName("symbolType")]
    public SymbolType SymbolType { get; set; }

    [JsonPropertyName("position")]
    public Point Position { get; set; }

    [JsonPropertyName("rotation")]
    public double Rotation { get; set; }

    [JsonPropertyName("flipH")]
    public bool FlipH { get; set; }

    [JsonPropertyName("flipV")]
    public bool FlipV { get; set; }

    [JsonPropertyName("color")]
    public Color SymbolColor { get; set; }

    [JsonPropertyName("localColor")]
    public Color LocalColor { get; set; }

    [JsonPropertyName("isHidden")]
    public bool IsHidden { get; set; }
}
