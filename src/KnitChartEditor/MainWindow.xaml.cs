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

    private void OnSymbolToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is not EditorViewModel vm) return;
        if (sender is not System.Windows.Controls.Primitives.ToggleButton toggleButton) return;
        if (toggleButton.Tag is not SymbolDefinition def) return;

        // 他のシンボルのトグルボタンをオフにする（ラジオボタン的な挙動）
        UncheckOtherSymbolToggles(toggleButton);

        // 配置モードに切替
        vm.SelectedSymbolType.Value = def.SymbolType;
        vm.SelectedTool.Value = EditorTool.Place;

        // 反復トグルを解除
        RepeatCircularToggle.IsChecked = false;

        StatusText.Text = $"配置: {def.DisplayName}";
    }

    private void OnSymbolToolUnchecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is not EditorViewModel vm) return;

        // 選択解除 → 選択モードに戻る
        if (vm.SelectedTool.Value == EditorTool.Place)
        {
            vm.SelectedTool.Value = EditorTool.Select;
            StatusText.Text = "選択モード";
        }
    }

    private void UncheckOtherSymbolToggles(System.Windows.Controls.Primitives.ToggleButton currentToggle)
    {
        if (SymbolToolItemsControl == null) return;
        
        for (int i = 0; i < SymbolToolItemsControl.Items.Count; i++)
        {
            var container = SymbolToolItemsControl.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
            if (container != null)
            {
                var toggle = FindVisualChild<System.Windows.Controls.Primitives.ToggleButton>(container);
                if (toggle != null && toggle != currentToggle)
                {
                    toggle.IsChecked = false;
                }
            }
        }
    }

    private T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T typedChild)
            {
                return typedChild;
            }
            var result = FindVisualChild<T>(child);
            if (result != null)
            {
                return result;
            }
        }
        return null;
    }

    private void OnRepeatToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is not EditorViewModel vm) return;

        vm.SelectedTool.Value = EditorTool.Repeat;

        // シンボル選択を解除
        UncheckOtherSymbolToggles(null!);

        StatusText.Text = "反復設定モード";
    }

    private void OnRepeatToolUnchecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is not EditorViewModel vm) return;

        vm.SelectedTool.Value = EditorTool.Select;
        StatusText.Text = "選択モード";
    }

    private void OnAdjustBackgroundToolChecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is not EditorViewModel vm) return;

        vm.SelectedTool.Value = EditorTool.AdjustBackground;
        StatusText.Text = "背景位置調整モード";
    }

    private void OnAdjustBackgroundToolUnchecked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (DataContext is not EditorViewModel vm) return;

        vm.SelectedTool.Value = EditorTool.Select;
        StatusText.Text = "選択モード";
    }

    /// <summary>
    /// ツール選択をリセットし、選択モードに戻す。
    /// 反復配置後やレイヤー切替時に呼ばれる。
    /// </summary>
    public void ResetToolSelection()
    {
        // シンボルトグルをすべてリセット
        if (SymbolToolItemsControl != null)
        {
            for (int i = 0; i < SymbolToolItemsControl.Items.Count; i++)
            {
                var container = SymbolToolItemsControl.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
                if (container != null)
                {
                    var toggle = FindVisualChild<System.Windows.Controls.Primitives.ToggleButton>(container);
                    if (toggle != null)
                    {
                        toggle.IsChecked = false;
                    }
                }
            }
        }

        RepeatCircularToggle.IsChecked = false;
        
        if (FindName("AdjustBgToggle") is System.Windows.Controls.Primitives.ToggleButton adjustBg)
        {
            adjustBg.IsChecked = false;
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
                // レイヤー種別が変わったらSelectツールにリセット
                vm.SelectedTool.Value = EditorTool.Select;
                ResetToolSelection();
                StatusText.Text = $"レイヤー: {selectedLayer.DisplayName.Value}";
            }
            else if (LayerListBox.SelectedItem is ImageLayerViewModel imageLayer)
            {
                vm.SetActiveLayer(null);
                vm.SelectedLayerContext.Value = imageLayer;
                // 画像レイヤーでは「選択」ツールにリセット
                vm.SelectedTool.Value = EditorTool.Select;
                ResetToolSelection();
                StatusText.Text = "レイヤー: (画像レイヤー)";
            }
            else
            {
                vm.SetActiveLayer(null);
                ResetToolSelection();
                StatusText.Text = "レイヤー: (なし)";
            }
        }
    }
}