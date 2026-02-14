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

    public ImageLayerViewModel(ImageLayer model) : base(model)
    {
        ImagePath = new ReactivePropertySlim<string?>(model.ImagePath);
        Position = new ReactivePropertySlim<Point>(model.Position);
        Scale = new ReactivePropertySlim<double>(model.Scale);
        Opacity = new ReactivePropertySlim<double>(model.Opacity);
    }

    public override void Dispose()
    {
        ImagePath.Dispose();
        Position.Dispose();
        Scale.Dispose();
        Opacity.Dispose();
        base.Dispose();
    }
}

/// <summary>
/// 記号レイヤーの ViewModel。
/// </summary>
public class SymbolLayerViewModel : LayerViewModelBase
{
    public override LayerType LayerType => LayerType.Symbol;

    public ObservableCollection<SymbolViewModel> Symbols { get; } = [];

    public SymbolLayerViewModel(SymbolLayer model) : base(model)
    {
    }

    public override void Dispose()
    {
        foreach (var symbol in Symbols)
        {
            symbol.Dispose();
        }
        base.Dispose();
    }
}
