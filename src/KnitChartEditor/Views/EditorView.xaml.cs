using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using KnitChartEditor.ViewModels;

namespace KnitChartEditor.Views;

public partial class EditorView : UserControl
{
    public EditorView()
    {
        InitializeComponent();
    }

    private bool _isDragging;
    private Point _lastMousePosition;
    private Point _lastMouseDownPosition;
    private bool _isFirstDragMove;
    private SymbolViewModel? _statusChangedSymbol = null;
    private bool _isPanning;
    private Point _lastPanPoint;
    private bool _isDraggingRepeatArea;
    private bool _isAdjustingBackground;
    private bool _isRectSelecting;
    private bool _rectSelectPending;
    private Point _rectSelectStartLogic;
    private bool _isCtrlPressed;

    public void ExportToPng(string filePath)
    {
        if (DataContext is not EditorViewModel vm) return;

        try
        {
            // エクスポート用UI（背景とガイドを隠す）を反映
            vm.IsExporting.Value = true;
            UpdateLayout();

            // 描画サイズを判定（TransformRoot 自体のサイズ）
            int width = (int)Math.Max(1, TransformRoot.ActualWidth);
            int height = (int)Math.Max(1, TransformRoot.ActualHeight);

            // RenderTargetBitmap生成
            // 96 DPI でレンダリング
            var rtb = new RenderTargetBitmap(width, height, 96d, 96d, System.Windows.Media.PixelFormats.Pbgra32);
            rtb.Render(TransformRoot);

            // エンコードして保存
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));

            using (var stream = File.Create(filePath))
            {
                encoder.Save(stream);
            }
        }
        finally
        {
            // 表示を戻す
            vm.IsExporting.Value = false;
            UpdateLayout();
        }
    }

    private void OnCanvasMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;

        double scaleFactor = e.Delta > 0 ? 1.1 : 0.9;
        double currentScale = vm.ViewportScale.Value;
        double newScale = currentScale * scaleFactor;

        // 制限
        if (newScale < 0.1) newScale = 0.1;
        if (newScale > 5.0) newScale = 5.0;

        // マウス位置を中心にズーム
        var border = (FrameworkElement)sender;
        var screenPos = e.GetPosition(border);

        var oldScale = vm.ViewportScale.Value;
        var oldOffset = vm.ViewportOffset.Value;

        // 論理座標（Model座標）を計算
        var modelPos = new Point((screenPos.X - oldOffset.X) / oldScale, (screenPos.Y - oldOffset.Y) / oldScale);

        // 新しいオフセットを計算（マウス位置が同じ論理座標を指すように）
        var newOffsetX = screenPos.X - (modelPos.X * newScale);
        var newOffsetY = screenPos.Y - (modelPos.Y * newScale);

        vm.ViewportScale.Value = newScale;
        vm.ViewportOffset.Value = new Point(newOffsetX, newOffsetY);

        e.Handled = true;
    }

    private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;

        // 中ボタンでパン開始
        if (e.ChangedButton == MouseButton.Middle)
        {
            _isPanning = true;
            _lastPanPoint = e.GetPosition((IInputElement)sender);
            ((IInputElement)sender).CaptureMouse();
            e.Handled = true;
        }
    }

    private void OnCanvasMouseUp(object sender, MouseButtonEventArgs e)
    {
        // 中ボタンリリースでパン終了
        if (e.ChangedButton == MouseButton.Middle && _isPanning)
        {
            _isPanning = false;
            ((IInputElement)sender).ReleaseMouseCapture();
            e.Handled = true;
        }
    }
    private SymbolViewModel? GetHitSymbol(object sender, MouseEventArgs e){
        var rootElement = (FrameworkElement)sender;
        SymbolViewModel? hitSymbol = null;
        // ヒットテスト実行
        var screenPoint = e.GetPosition(rootElement);

        var vm = (EditorViewModel)DataContext;
        var activeLayer = vm.Layers.OfType<SymbolLayerViewModel>().FirstOrDefault(layer => layer.IsActive.Value);
        if (activeLayer == null) return null;

        System.Windows.Media.VisualTreeHelper.HitTest(
            rootElement,
            null, 
            new System.Windows.Media.HitTestResultCallback(result =>
            {
                if (result.VisualHit is System.Windows.Shapes.Rectangle rect &&
                    FindAncestorDataContext<SymbolViewModel>(rect) is SymbolViewModel symbolVM)
                {
                    if (activeLayer.Symbols.Contains(symbolVM) &&
                        IsPixelVisible(rect, screenPoint, rootElement, symbolVM.CachedHitTestBitmap))
                    {
                        hitSymbol = symbolVM;
                        return System.Windows.Media.HitTestResultBehavior.Stop;
                    }
                }
                return System.Windows.Media.HitTestResultBehavior.Continue;
            }),
            new System.Windows.Media.PointHitTestParameters(screenPoint));
        return hitSymbol;
    }

    private void OnCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        if (_isPanning) return;

        // 論理座標取得（LayersControlに対する座標を取得することで、RenderTransformの逆変換を利用）
        var logicPoint = e.GetPosition(LayersControl);

        // 配置ツールの場合
        if (vm.SelectedTool.Value == EditorTool.Place)
        {
            // Canvasサイズも論理座標系で必要だが、LayersControl は ItemsControl なので ActualWidth/Height が
            // 自動的にストレッチされていれば使える。
            // しかし ItemsPanel は Grid なので制約なしで広がっている可能性が高い。
            // 背景レイヤー等のサイズを基準にするべきだが、今回は無限キャンバス的に振る舞うか、
            // 固定サイズならそのサイズを使う。
            // ひとまず配置はクリック位置に行う。
            
            // ViewModel の PlaceSymbol は CanvasSize を受け取って Clamp しているが、
            // 無限キャンバスなら Clamp 不要、あるいは固定サイズ（例えば A4）があるならそれを使う。
            // 現状は画面サイズ (rootElement.ActualWidth) を渡していたが、ズーム時はこれは不適切。
            // しかし論理的なキャンバスサイズは未定義（KnitDocumentにSizeがない）。
            // 暫定的に「現在の表示領域を論理座標に変換したサイズ」を渡すか、あるいは Clamp を無効化するべき。
            // ここでは一旦、非常に大きなサイズを渡しておくか、ViewModel側でClampロジックを見直す必要がある。
            // 今回は画面外への配置も許可する方向で、Clamp用のサイズを大きく取る。
            var infiniteSize = new Size(100000, 100000); 
            
            vm.PlaceSymbol(logicPoint, infiniteSize);
            return;
        }

        // 反復設定ツールの場合
        if (vm.SelectedTool.Value == EditorTool.Repeat)
        {
            vm.AddRepeat(logicPoint);
            
            _isDraggingRepeatArea = true;
            _lastMousePosition = logicPoint;
            ((IInputElement)sender).CaptureMouse();
            e.Handled = true;

            // 配置後、選択モードに自動復帰
            vm.SelectedTool.Value = EditorTool.Select;
            if (Application.Current.MainWindow is MainWindow mainWindow)
            {
                mainWindow.ResetToolSelection();
            }
            return;
        }

        // 背景位置調整ツールの場合
        if (vm.SelectedTool.Value == EditorTool.AdjustBackground)
        {
            var imageLayer = vm.Layers.OfType<ImageLayerViewModel>().FirstOrDefault();
            if (imageLayer != null && imageLayer.IsVisible.Value)
            {
                _isAdjustingBackground = true;
                _lastMousePosition = logicPoint;
                ((IInputElement)sender).CaptureMouse();
                e.Handled = true;
            }
            return;
        }

        // 選択ツールの場合
        if (vm.SelectedTool.Value == EditorTool.Select)
        {
            var hitSymbol = GetHitSymbol(sender, e);

            // Ctrl キーまたは Shift キーの状態を確認
            _isCtrlPressed = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

            if (hitSymbol != null)
            {
                // Ctrl キーが押されていない場合、既存の選択をクリア
                if (!_isCtrlPressed && !vm.SelectedSymbols.Contains(hitSymbol))
                {
                    vm.ClearSelection();
                }
                
                // クリックされたシンボルを選択状態にする
                var added = vm.AddToSelection(hitSymbol);
                if(added) _statusChangedSymbol = hitSymbol;
                _isDragging = true;
                _isFirstDragMove = true;
                
                // ドラッグ開始座標は論理座標で保存
                _lastMousePosition = logicPoint;
                _lastMouseDownPosition = logicPoint;
                ((IInputElement)sender).CaptureMouse();
                e.Handled = true;
            }
            else
            {
                // 空白領域のクリック：矩形選択の準備を開始
                if (!_isCtrlPressed)
                {
                    vm.ClearSelection();
                }

                _rectSelectPending = true;
                _rectSelectStartLogic = logicPoint;
                _lastMousePosition = logicPoint;
                ((IInputElement)sender).CaptureMouse();
                e.Handled = true;
            }
        }
    }

    private void OnCanvasMouseMove(object sender, MouseEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        var element = (IInputElement)sender;
        var currentScreenPos = e.GetPosition(element);

        if (_isPanning)
        {
            var diff = currentScreenPos - _lastPanPoint;
            var newOffset = new Point(vm.ViewportOffset.Value.X + diff.X, vm.ViewportOffset.Value.Y + diff.Y);
            vm.ViewportOffset.Value = newOffset;
            _lastPanPoint = currentScreenPos;
            return;
        }

        if (_isDraggingRepeatArea && vm.ActiveRepeat.Value != null)
        {
            var currentLogicPos = e.GetPosition(LayersControl);
            vm.ActiveRepeat.Value.Center.Value = currentLogicPos;
            _lastMousePosition = currentLogicPos;
            return; // Center.SubscribeがUpdateVirtualSymbolsを呼ぶ
        }

        if (_isAdjustingBackground)
        {
            var currentLogicPos = e.GetPosition(LayersControl);
            var offset = currentLogicPos - _lastMousePosition;
            var imageLayer = vm.Layers.OfType<ImageLayerViewModel>().FirstOrDefault();
            
            if (imageLayer != null)
            {
                var oldPos = imageLayer.Position.Value;
                imageLayer.Position.Value = new Point(oldPos.X + offset.X, oldPos.Y + offset.Y);
            }
            _lastMousePosition = currentLogicPos;
            return;
        }

        // 矩形選択のドラッグ処理
        if (_rectSelectPending || _isRectSelecting)
        {
            var currentLogicPos = e.GetPosition(LayersControl);

            if (_rectSelectPending)
            {
                // 最初のMouseMoveで矩形選択を開始
                _rectSelectPending = false;
                _isRectSelecting = true;
                SelectionRectangle.Visibility = Visibility.Visible;
            }

            // 矩形の座標を計算（論理座標）
            double x = Math.Min(_rectSelectStartLogic.X, currentLogicPos.X);
            double y = Math.Min(_rectSelectStartLogic.Y, currentLogicPos.Y);
            double w = Math.Abs(currentLogicPos.X - _rectSelectStartLogic.X);
            double h = Math.Abs(currentLogicPos.Y - _rectSelectStartLogic.Y);

            Canvas.SetLeft(SelectionRectangle, x);
            Canvas.SetTop(SelectionRectangle, y);
            SelectionRectangle.Width = w;
            SelectionRectangle.Height = h;
            return;
        }

        if (_isDragging && vm.SelectedSymbols.Count > 0)
        {
            // 論理座標での移動量計算
            var currentLogicPos = e.GetPosition(LayersControl);
            
            // Ctrl キーの状態はマウス押下時の状態を使用
            // Shift キーの状態を確認
            bool isShiftPressed = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            if(isShiftPressed)
            {
                var totalOffset = currentLogicPos - _lastMouseDownPosition;
                double absX = Math.Abs(totalOffset.X);
                double absY = Math.Abs(totalOffset.Y);

                if (absX > absY)
                {
                    currentLogicPos.Y = _lastMouseDownPosition.Y; // Y方向の移動を制限
                }
                else
                {
                    currentLogicPos.X = _lastMouseDownPosition.X; // X方向の移動を制限
                }
            }
            var offset = currentLogicPos - _lastMousePosition;
            var moveFlag = offset.X != 0 && offset.Y != 0;

            // Ctrl+ドラッグ：最初の移動イベントでコピーを実行し、その後は貼り付けたシンボルを移動
            if (_isCtrlPressed && _isFirstDragMove && moveFlag)
            {
                vm.CopySelectedSymbols();
                var pastedSymbols = vm.PasteSymbols(0, 0);
                
                vm.ClearSelection();
                foreach (var symbol in pastedSymbols)
                {
                    vm.AddToSelection(symbol);
                }
            }
            if(moveFlag) _isFirstDragMove = false;
            
            foreach (var symbol in vm.SelectedSymbols)
            {
                var newPos = new Point(symbol.Position.Value.X + offset.X,
                                        symbol.Position.Value.Y + offset.Y);
                symbol.Position.Value = newPos;
                symbol.SyncToModel();
            }
            
            _lastMousePosition = currentLogicPos;
        }
    }

    private void OnCanvasMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var element = (IInputElement)sender;
        if (_isRectSelecting || _rectSelectPending)
        {
            // 矩形選択の完了処理
            if (_isRectSelecting)
            {
                var vm = (EditorViewModel)DataContext;
                var activeLayer = vm.Layers.OfType<SymbolLayerViewModel>().FirstOrDefault(layer => layer.IsActive.Value);
                if (activeLayer != null){

                    var endLogicPos = e.GetPosition(LayersControl);

                    double x1 = Math.Min(_rectSelectStartLogic.X, endLogicPos.X);
                    double y1 = Math.Min(_rectSelectStartLogic.Y, endLogicPos.Y);
                    double x2 = Math.Max(_rectSelectStartLogic.X, endLogicPos.X);
                    double y2 = Math.Max(_rectSelectStartLogic.Y, endLogicPos.Y);
                    var selectionRect = new Rect(x1, y1, x2 - x1, y2 - y1);

                    // Ctrlキー判定（追加選択）
                    bool isCtrlPressed = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
                    if (!isCtrlPressed)
                    {
                        vm.ClearSelection();
                    }

                    foreach (var symbol in activeLayer.Symbols)
                    {
                        if (selectionRect.Contains(symbol.Position.Value))
                        {
                            vm.AddToSelection(symbol);
                        }
                    }
                }
            }

            // 矩形を非表示に
            SelectionRectangle.Visibility = Visibility.Collapsed;
            element.ReleaseMouseCapture();
        }
        else if (_isDragging || _isDraggingRepeatArea || _isAdjustingBackground)
        {
            if (_isDragging && _lastMouseDownPosition == e.GetPosition(LayersControl))
            {
                var vm = (EditorViewModel)DataContext;
                if(vm.SelectedSymbols.Count > 0){
                    var hitSymbol = GetHitSymbol(sender, e);
                    // 注意：ButtonDown時に未選択→選択に変化したシンボルは状態を維持する
                    if (hitSymbol != null && hitSymbol != _statusChangedSymbol && vm.SelectedSymbols.Contains(hitSymbol)){
                        vm.ToggleSelection(hitSymbol);
                    }
                }
            }
            element.ReleaseMouseCapture();

            // ドラッグ終了時に反復表示を同期（ドラッグ中は抑制）
            if (_isDragging)
            {
                var vm2 = (EditorViewModel)DataContext;
                vm2.RequestUpdateRepeats();
            }
        }
        _isDragging = false;
        _isDraggingRepeatArea = false;
        _isAdjustingBackground = false;
        _isRectSelecting = false;
        _rectSelectPending = false;
        _isFirstDragMove = false;
        _statusChangedSymbol = null;
    }

    /// <summary>
    /// クリックされたピクセルが透過でないか判定する
    /// </summary>
    private static bool IsPixelVisible(System.Windows.Shapes.Rectangle rect, Point globalHitPoint,
        UIElement rootVisual, System.Windows.Media.Imaging.FormatConvertedBitmap? cachedBitmap = null)
    {
        // OpacityMask が ImageBrush でなければ当たり判定あり
        if (rect.OpacityMask is not System.Windows.Media.ImageBrush maskBrush) return true;
        if (maskBrush.ImageSource is not System.Windows.Media.Imaging.BitmapSource bitmap) return true;

        try
        {
            // Root → Rectangle 座標変換（RenderTransform 考慮）
            var transform = rootVisual.TransformToDescendant(rect);
            var localPoint = transform.Transform(globalHitPoint);

            // Rectangle 範囲外
            if (localPoint.X < 0 || localPoint.X >= rect.ActualWidth ||
                localPoint.Y < 0 || localPoint.Y >= rect.ActualHeight)
            {
                return false;
            }

            // Rectangle → Bitmap 座標変換
            int x = (int)(localPoint.X / rect.ActualWidth * bitmap.PixelWidth);
            int y = (int)(localPoint.Y / rect.ActualHeight * bitmap.PixelHeight);

            if (x < 0 || x >= bitmap.PixelWidth || y < 0 || y >= bitmap.PixelHeight)
                return false;

            // キャッシュ済みBGRA32ビットマップを使用（なければフォールバック生成）
            var converted = cachedBitmap ?? new System.Windows.Media.Imaging.FormatConvertedBitmap(
                bitmap,
                System.Windows.Media.PixelFormats.Bgra32,
                null,
                0);

            byte[] pixels = new byte[4];
            converted.CopyPixels(new Int32Rect(x, y, 1, 1), pixels, 4, 0);

            // Alpha チェック（OpacityMask の透明部分を無視）
            return pixels[3] > 10;
        }
        catch
        {
            // 例外時は安全側（ヒット扱い）
            return true;
        }
    }


    private static T? FindAncestorDataContext<T>(FrameworkElement? element) where T : class
    {
        while (element != null)
        {
            if (element.DataContext is T target)
            {
                return target;
            }
            element = System.Windows.Media.VisualTreeHelper.GetParent(element) as FrameworkElement;
        }
        return null;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;

        var isCtrlPressed = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

        if (isCtrlPressed && e.Key == Key.C)
        {
            // Ctrl+C：コピー
            vm.CopySelectedSymbols();
            e.Handled = true;
        }
        else if (isCtrlPressed && e.Key == Key.V)
        {
            // Ctrl+V：貼り付け
            var pastedSymbols = vm.PasteSymbols();

            // 貼り付けられたシンボルを選択状態に変更
            // コピー元のシンボルを_draggingSymbolsから削除し、
            // 貼り付けられたシンボルを追加
            vm.ClearSelection();

            foreach (var symbol in pastedSymbols)
            {
                vm.AddToSelection(symbol);
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            // Del：削除
            vm.DeleteSelectedSymbols();
            e.Handled = true;
        }
    }
}
