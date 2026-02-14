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

    private void OnCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is EditorViewModel vm && vm.SelectedTool.Value == EditorTool.Place)
        {
            var element = (FrameworkElement)sender;
            var position = e.GetPosition(element);
            var size = new Size(element.ActualWidth, element.ActualHeight);
            vm.PlaceSymbol(position, size);
        }
    }
}
