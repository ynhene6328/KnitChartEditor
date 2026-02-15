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

    private void OnCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        var rootElement = (FrameworkElement)sender;

        // 配置ツールの場合
        if (vm.SelectedTool.Value == EditorTool.Place)
        {
            var element = (FrameworkElement)sender;
            var position = e.GetPosition(element);
            var size = new Size(element.ActualWidth, element.ActualHeight);
            vm.PlaceSymbol(position, size);
            return;
        }

        // 選択ツールの場合
        if (vm.SelectedTool.Value == EditorTool.Select)
        {
            var hitPoint = e.GetPosition(rootElement);
            SymbolViewModel? hitSymbol = null;

            // ヒットテスト実行（手前から奥へ）
            System.Windows.Media.VisualTreeHelper.HitTest(
                rootElement,
                null, // フィルタなし
                new System.Windows.Media.HitTestResultCallback(result =>
                {
                    // ビジュアルが Image かつ DataContext が SymbolViewModel か
                    if (result.VisualHit is Image image &&
                        FindAncestorDataContext<SymbolViewModel>(image) is SymbolViewModel symbolVM)
                    {
                        // 透過チェック
                        if (IsPixelVisible(image, hitPoint, rootElement))
                        {
                            hitSymbol = symbolVM;
                            return System.Windows.Media.HitTestResultBehavior.Stop; // 発見、終了
                        }
                    }
                    // 画像以外、または透明ピクセルなら次へ
                    return System.Windows.Media.HitTestResultBehavior.Continue;
                }),
                new System.Windows.Media.PointHitTestParameters(hitPoint));

            // 結果を反映
            vm.SelectSymbol(hitSymbol);

            if (hitSymbol != null)
            {
                _isDragging = true;
                _draggingSymbol = hitSymbol;
                _lastMousePosition = e.GetPosition(rootElement); // sender is IInputElement
                ((IInputElement)sender).CaptureMouse();
                e.Handled = true;
            }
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

    private void OnCanvasMouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging && _draggingSymbol != null)
        {
            var currentPos = e.GetPosition((IInputElement)sender);
            var offset = currentPos - _lastMousePosition;

            var newPos = new Point(_draggingSymbol.Position.Value.X + offset.X,
                                   _draggingSymbol.Position.Value.Y + offset.Y);

            _draggingSymbol.Position.Value = newPos;
            _draggingSymbol.SyncToModel(); // Modelにも反映
            _lastMousePosition = currentPos;
        }
    }

    private void OnCanvasMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            _draggingSymbol = null;
            ((IInputElement)sender).ReleaseMouseCapture();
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
