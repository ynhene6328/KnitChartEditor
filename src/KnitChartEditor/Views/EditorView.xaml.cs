using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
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
    private List<SymbolViewModel> _draggingSymbols = [];

    private bool _isPanning;
    private Point _lastPanPoint;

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

        // 中ボタン または Alt+左ボタン でパン開始
        if (e.ChangedButton == MouseButton.Middle || (e.ChangedButton == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.Alt))
        {
            _isPanning = true;
            _lastPanPoint = e.GetPosition((IInputElement)sender);
            ((IInputElement)sender).CaptureMouse();
            e.Handled = true;
        }
    }

    private void OnCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        if (_isPanning) return;

        var rootElement = (FrameworkElement)sender;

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

        // 選択ツールの場合
        if (vm.SelectedTool.Value == EditorTool.Select)
        {
            SymbolViewModel? hitSymbol = null;

            // ヒットテスト実行
            // LayersControl に対してヒットテストを行うと論理座標系で行われる？
            // VisualTreeHelper.HitTest(reference, point) の point は reference 上の座標。
            // LayersControl を reference にすれば論理座標でヒットテスト可能。
            
            // しかし sender (Border) から始めたほうが確実（Transform含む）。
            // HitTest の point パラメータは rootElement 上の座標。
            var screenPoint = e.GetPosition(rootElement);

            System.Windows.Media.VisualTreeHelper.HitTest(
                rootElement,
                null, 
                new System.Windows.Media.HitTestResultCallback(result =>
                {
                    if (result.VisualHit is System.Windows.Shapes.Rectangle rect &&
                        FindAncestorDataContext<SymbolViewModel>(rect) is SymbolViewModel symbolVM)
                    {
                        if (IsPixelVisible(rect, screenPoint, rootElement))
                        {
                            hitSymbol = symbolVM;
                            return System.Windows.Media.HitTestResultBehavior.Stop;
                        }
                    }
                    return System.Windows.Media.HitTestResultBehavior.Continue;
                }),
                new System.Windows.Media.PointHitTestParameters(screenPoint));

            // Ctrl キーまたは Shift キーの状態を確認
            bool isCtrlPressed = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            bool isShiftPressed = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            if (hitSymbol != null)
            {
                // 複数選択モード
                if (isCtrlPressed)
                {
                    // Ctrl+クリック：トグル（追加/削除）
                    vm.ToggleSelection(hitSymbol);
                }
                else if (isShiftPressed && vm.SelectedSymbols.Count > 0)
                {
                    // Shift+クリック：範囲選択（簡易実装：最後の選択から現在のクリック対象までのZ順）
                    // 本来は別の選択方法もあるが、ここでは単に複数選択に追加
                    vm.AddToSelection(hitSymbol);
                }
                else
                {
                    // 通常クリック：単一選択に置き換え
                    vm.SelectSymbol(hitSymbol);
                }

                _isDragging = true;
                _draggingSymbols = [..vm.SelectedSymbols];
                // ドラッグ開始座標は論理座標で保存
                _lastMousePosition = logicPoint;
                ((IInputElement)sender).CaptureMouse();
                e.Handled = true;
            }
            else
            {
                // 空ファイル領域のクリック：選択をクリア
                vm.ClearSelection();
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

        if (_isDragging && _draggingSymbols.Count > 0)
        {
            // 論理座標での移動量計算
            var currentLogicPos = e.GetPosition(LayersControl);
            var offset = currentLogicPos - _lastMousePosition;

            // 選択中の全シンボルを移動
            foreach (var symbol in _draggingSymbols)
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
        if (_isPanning)
        {
            _isPanning = false;
            element.ReleaseMouseCapture();
        }
        else if (_isDragging)
        {
            _isDragging = false;
            _draggingSymbols.Clear();
            element.ReleaseMouseCapture();
        }
    }

    /// <summary>
    /// クリックされたピクセルが透過でないか判定する
    /// </summary>
    private static bool IsPixelVisible(System.Windows.Shapes.Rectangle rect, Point globalHitPoint, UIElement rootVisual)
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

            // BGRA32 に変換（Alpha 取得用）
            var converted = new System.Windows.Media.Imaging.FormatConvertedBitmap(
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
}
