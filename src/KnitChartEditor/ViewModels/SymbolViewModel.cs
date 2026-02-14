using System.Windows;
using KnitChartEditor.Models;
using Reactive.Bindings;

namespace KnitChartEditor.ViewModels;

/// <summary>
/// 1つの編み図記号を表す ViewModel。
/// </summary>
public class SymbolViewModel : IDisposable
{
    private readonly Symbol _model;

    public string Id => _model.Id;

    public ReactivePropertySlim<Point> Position { get; }
    public ReactivePropertySlim<double> Rotation { get; }
    public ReactivePropertySlim<double> Scale { get; }
    public ReactivePropertySlim<bool> FlipH { get; }
    public ReactivePropertySlim<bool> FlipV { get; }
    public ReactivePropertySlim<int> ZIndex { get; }
    public ReactivePropertySlim<bool> IsSelected { get; }

    public SymbolType SymbolType => _model.SymbolType;

    /// <summary>描画用の画像リソースパス</summary>
    public string ImageSource { get; }

    public SymbolViewModel(Symbol model, string imageSource)
    {
        _model = model;
        ImageSource = imageSource;

        Position = new ReactivePropertySlim<Point>(model.Position);
        Rotation = new ReactivePropertySlim<double>(model.Rotation);
        Scale = new ReactivePropertySlim<double>(model.Scale);
        FlipH = new ReactivePropertySlim<bool>(model.FlipH);
        FlipV = new ReactivePropertySlim<bool>(model.FlipV);
        ZIndex = new ReactivePropertySlim<int>(model.ZIndex);
        IsSelected = new ReactivePropertySlim<bool>(false);
    }

    /// <summary>
    /// ViewModel の状態を Model に反映する。
    /// </summary>
    public void SyncToModel()
    {
        _model.Position = Position.Value;
        _model.Rotation = Rotation.Value;
        _model.Scale = Scale.Value;
        _model.FlipH = FlipH.Value;
        _model.FlipV = FlipV.Value;
        _model.ZIndex = ZIndex.Value;
    }

    public void Dispose()
    {
        Position.Dispose();
        Rotation.Dispose();
        Scale.Dispose();
        FlipH.Dispose();
        FlipV.Dispose();
        ZIndex.Dispose();
        IsSelected.Dispose();
    }
}
