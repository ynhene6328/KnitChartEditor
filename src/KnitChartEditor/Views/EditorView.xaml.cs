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
    private SymbolViewModel? _draggingSymbol;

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
                    if (result.VisualHit is Image image &&
                        FindAncestorDataContext<SymbolViewModel>(image) is SymbolViewModel symbolVM)
                    {
                        // 透過チェック判定には、rootElement (Border) からの座標変換を用いる
                        // IsPixelVisible 内の TransformToDescendant は RenderTransform を考慮してくれるはず
                        if (IsPixelVisible(image, screenPoint, rootElement))
                        {
                            hitSymbol = symbolVM;
                            return System.Windows.Media.HitTestResultBehavior.Stop;
                        }
                    }
                    return System.Windows.Media.HitTestResultBehavior.Continue;
                }),
                new System.Windows.Media.PointHitTestParameters(screenPoint));

            vm.SelectSymbol(hitSymbol);

            if (hitSymbol != null)
            {
                _isDragging = true;
                _draggingSymbol = hitSymbol;
                // ドラッグ開始座標は論理座標で保存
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

        if (_isDragging && _draggingSymbol != null)
        {
            // 論理座標での移動量計算
            var currentLogicPos = e.GetPosition(LayersControl);
            var offset = currentLogicPos - _lastMousePosition;

            var newPos = new Point(_draggingSymbol.Position.Value.X + offset.X,
                                   _draggingSymbol.Position.Value.Y + offset.Y);

            _draggingSymbol.Position.Value = newPos;
            _draggingSymbol.SyncToModel();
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
            _draggingSymbol = null;
            element.ReleaseMouseCapture();
        }
    }

    /// <summary>
    /// クリックされたピクセルが透過でないか判定する
    /// </summary>
    private static bool IsPixelVisible(Image image, Point globalHitPoint, UIElement rootVisual)
    {
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource bitmap) return true;

        try
        {
            // Root(Canvas/Border) 座標 -> Image 座標へ変換
            var transform = rootVisual.TransformToDescendant(image);
            var localPoint = transform.Transform(globalHitPoint);

            // 画像範囲外チェック（回転などでバウンディングボックス内でも画像外の可能性があるため）
            if (localPoint.X < 0 || localPoint.X >= image.ActualWidth ||
                localPoint.Y < 0 || localPoint.Y >= image.ActualHeight)
            {
                return false;
            }

            // Image座標 -> Bitmap座標 に正規化して変換
            int x = (int)(localPoint.X / image.ActualWidth * bitmap.PixelWidth);
            int y = (int)(localPoint.Y / image.ActualHeight * bitmap.PixelHeight);

            // 範囲再チェック
            if (x < 0 || x >= bitmap.PixelWidth || y < 0 || y >= bitmap.PixelHeight) return false;

            // BGRA32形式に変換してピクセル読み込み（確実にAlphaを取得するため）
            var converted = new System.Windows.Media.Imaging.FormatConvertedBitmap(bitmap, System.Windows.Media.PixelFormats.Bgra32, null, 0);
            byte[] pixels = new byte[4];
            
            // 1ピクセル取得
            converted.CopyPixels(new Int32Rect(x, y, 1, 1), pixels, 4, 0);

            // Alpha値チェック (閾値 10/255)
            // BGRA なので pixels[3] が Alpha
            return pixels[3] > 10;
        }
        catch (Exception)
        {
            // 変換エラー等は安全側に倒してクリック有効とする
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
