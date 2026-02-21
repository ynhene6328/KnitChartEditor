using System.Windows;
using System.Windows.Controls;
using KnitChartEditor.Models;
using KnitChartEditor.ViewModels;

namespace KnitChartEditor;

public partial class MainWindow : Window
{
    private EditorViewModel ViewModel => (EditorViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnSelectToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is EditorViewModel vm)
        {
            vm.SelectedTool.Value = EditorTool.Select;
            StatusText.Text = "選択ツール";
        }
    }

    private void OnPlaceToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is EditorViewModel vm)
        {
            vm.SelectedTool.Value = EditorTool.Place;
            StatusText.Text = "配置ツール";
        }
    }

    private void OnRepeatToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is EditorViewModel vm)
        {
            vm.SelectedTool.Value = EditorTool.Repeat;
            StatusText.Text = "反復設定ツール";
        }
    }

    private void OnSymbolTypeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is EditorViewModel vm && sender is ComboBox comboBox && comboBox.SelectedItem is SymbolDefinition def)
        {
            vm.SelectedSymbolType.Value = def.SymbolType;
            StatusText.Text = $"記号: {def.DisplayName}";
        }
    }
}