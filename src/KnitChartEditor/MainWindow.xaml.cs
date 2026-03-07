using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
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

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
            DefaultExt = ".json"
        };
        if (dialog.ShowDialog() == true)
        {
            ViewModel.LoadDocument(dialog.FileName);
            StatusText.Text = $"開きました: {dialog.FileName}";
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
            DefaultExt = ".json"
        };
        if (dialog.ShowDialog() == true)
        {
            ViewModel.SaveDocument(dialog.FileName);
            StatusText.Text = $"保存しました: {dialog.FileName}";
        }
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "PNG Image (*.png)|*.png",
            DefaultExt = ".png"
        };
        if (dialog.ShowDialog() == true)
        {
            MainEditorView.ExportToPng(dialog.FileName);
            StatusText.Text = $"画像を出力しました: {dialog.FileName}";
        }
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

    private void OnAdjustBackgroundToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is EditorViewModel vm)
        {
            vm.SelectedTool.Value = EditorTool.AdjustBackground;
            StatusText.Text = "背景位置調整ツール";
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

    private void OnSymbolColorClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string colorName)
        {
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(colorName);
            vm.ChangeSelectedSymbolsColor(color);
        }
    }

    private void OnLocalColorClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string colorName)
        {
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(colorName);
            vm.ChangeSelectedSymbolsLocalColor(color);
        }
    }

    private void OnLocalColorResetClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        vm.ChangeSelectedSymbolsLocalColor(System.Windows.Media.Colors.Transparent);
    }

    private void OnToggleHiddenClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        vm.ToggleSelectedSymbolsHidden();
    }

    private void OnAddLayerClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        var newLayer = vm.AddSymbolLayer();
        LayerListBox.SelectedItem = newLayer;
    }

    private void OnRemoveLayerClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        if (vm.ActiveLayer.Value != null)
        {
            vm.RemoveSymbolLayer(vm.ActiveLayer.Value);
            LayerListBox.SelectedItem = vm.ActiveLayer.Value;
        }
    }

    private void OnLayerSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is EditorViewModel vm)
        {
            if (LayerListBox.SelectedItem is SymbolLayerViewModel selectedLayer)
            {
                vm.SetActiveLayer(selectedLayer);
                StatusText.Text = $"レイヤー: {selectedLayer.DisplayName.Value}";
            }
            else if (LayerListBox.SelectedItem is ImageLayerViewModel imageLayer)
            {
                vm.SetActiveLayer(null);
                vm.SelectedLayerContext.Value = imageLayer;
                StatusText.Text = "レイヤー: (画像レイヤー)";
            }
            else
            {
                vm.SetActiveLayer(null);
                StatusText.Text = "レイヤー: (なし)";
            }
        }
    }
}