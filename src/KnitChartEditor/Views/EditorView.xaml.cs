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
            // クリックされた要素の DataContext が SymbolViewModel か確認
            // ItemsControl内のテンプレート構造に依存するため、VisualTreeを遡るか、
            // OriginalSource の DataContext を確認する。
            var element = e.OriginalSource as FrameworkElement;
            // 親要素を辿って SymbolViewModel を探す（BorderやImage等がクリックされるため）
            var symbolVM = FindAncestorDataContext<SymbolViewModel>(element);

            vm.SelectSymbol(symbolVM);

            if (symbolVM != null)
            {
                _isDragging = true;
                _draggingSymbol = symbolVM;
                _lastMousePosition = e.GetPosition((IInputElement)sender);
                ((IInputElement)sender).CaptureMouse();
                e.Handled = true;
            }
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
