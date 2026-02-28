using System.Collections.ObjectModel;
using System.Windows;
using KnitChartEditor.Models;
using Reactive.Bindings;

namespace KnitChartEditor.ViewModels;

/// <summary>
/// レイヤーの基底 ViewModel。
/// </summary>
public abstract class LayerViewModelBase : IDisposable
{
    public string Id { get; }
    public abstract LayerType LayerType { get; }

    public ReactivePropertySlim<bool> IsVisible { get; }
    public ReactivePropertySlim<int> ZIndex { get; }

    protected LayerViewModelBase(LayerBase model)
    {
        Id = model.Id;
        IsVisible = new ReactivePropertySlim<bool>(model.IsVisible);
        ZIndex = new ReactivePropertySlim<int>(model.ZIndex);
    }

    public virtual void Dispose()
    {
        IsVisible.Dispose();
        ZIndex.Dispose();
    }
}

/// <summary>
/// 画像レイヤーの ViewModel。
/// </summary>
public class ImageLayerViewModel : LayerViewModelBase
{
    public override LayerType LayerType => LayerType.Image;

    public ReactivePropertySlim<string?> ImagePath { get; }
    public ReactivePropertySlim<Point> Position { get; }
    public ReactivePropertySlim<double> Scale { get; }
    public ReactivePropertySlim<double> Opacity { get; }

    public ReactiveCommand<FrameworkElement?> SelectImageCommand { get; }

    public ImageLayerViewModel(ImageLayer model) : base(model)
    {
        ImagePath = new ReactivePropertySlim<string?>(model.ImagePath);
        Position = new ReactivePropertySlim<Point>(model.Position);
        Scale = new ReactivePropertySlim<double>(model.Scale);
        Opacity = new ReactivePropertySlim<double>(model.Opacity);

        SelectImageCommand = new ReactiveCommand<FrameworkElement?>();
        SelectImageCommand.Subscribe(SelectImage);
    }

    private void SelectImage(FrameworkElement? container)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif|All Files|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            var fileName = dialog.FileName;
            ImagePath.Value = fileName;

            if (container != null && container.ActualWidth > 0 && container.ActualHeight > 0)
            {
                try 
                {
                    var bitmap = new System.Windows.Media.Imaging.BitmapImage(new Uri(fileName));
                    double imgW = bitmap.PixelWidth; // PixelWidth is reliable for physical size
                    double imgH = bitmap.PixelHeight;

                    // DPI考慮が必要かもしれないが、WPFのImageはDPIに応じてサイズが変わる。
                    // BitmapImage.Width/Height はDPI考慮後のWPF単位サイズを返すのでこちらを使うのが適切。
                    imgW = bitmap.Width;
                    imgH = bitmap.Height;

                    double containerW = container.ActualWidth;
                    double containerH = container.ActualHeight;

                    if (imgW > 0 && imgH > 0)
                    {
                        double scaleX = containerW / imgW;
                        double scaleY = containerH / imgH;
                        double scale = Math.Min(scaleX, scaleY);

                        // 全体が収まるサイズ
                        Scale.Value = scale;

                        // 中央配置
                        double scaledW = imgW * scale;
                        double scaledH = imgH * scale;

                        double x = (containerW - scaledW) / 2;
                        double y = (containerH - scaledH) / 2;

                        Position.Value = new Point(x, y);
                    }
                }
                catch (Exception ex)
                {
                    // 画像読み込みエラーなどは無視またはログ
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }
        }
    }

    public override void Dispose()
    {
        ImagePath.Dispose();
        Position.Dispose();
        Scale.Dispose();
        Opacity.Dispose();
        SelectImageCommand.Dispose();
        base.Dispose();
    }
}

/// <summary>
/// 記号レイヤーの ViewModel。
/// </summary>
public class SymbolLayerViewModel : LayerViewModelBase
{
    public override LayerType LayerType => LayerType.Symbol;

    /// <summary>このレイヤーがアクティブ（編集対象）かどうか</summary>
    public ReactivePropertySlim<bool> IsActive { get; }

    /// <summary>レイヤー表示名</summary>
    public ReactivePropertySlim<string> DisplayName { get; }

    public ObservableCollection<SymbolViewModel> Symbols { get; } = [];

    /// <summary>このレイヤーの反復設定ViewModel（null=未設定）</summary>
    public ReactivePropertySlim<RepeatViewModel?> Repeat { get; }

    public SymbolLayerViewModel(SymbolLayer model) : base(model)
    {
        IsActive = new ReactivePropertySlim<bool>(false);
        DisplayName = new ReactivePropertySlim<string>(
            string.IsNullOrEmpty(model.DisplayName) ? model.Id : model.DisplayName);
        Repeat = new ReactivePropertySlim<RepeatViewModel?>(null);
    }

    public override void Dispose()
    {
        foreach (var symbol in Symbols)
        {
            symbol.Dispose();
        }
        Repeat.Value?.Dispose();
        Repeat.Dispose();
        DisplayName.Dispose();
        IsActive.Dispose();
        base.Dispose();
    }
}
