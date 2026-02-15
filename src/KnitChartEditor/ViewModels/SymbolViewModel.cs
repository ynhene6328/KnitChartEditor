using System.Windows;
using System.Windows.Media;
using KnitChartEditor.Models;
using Reactive.Bindings;
using Reactive.Bindings.Extensions;
using System.Reactive.Linq;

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
    
    /// <summary>
    /// 表示用のスケール（個別の Scale * 全体 GlobalScale）。
    /// View はこちらをバインドする。
    /// </summary>
    public ReadOnlyReactivePropertySlim<double> DisplayScale { get; }

    public ReactivePropertySlim<bool> FlipH { get; }
    public ReactivePropertySlim<bool> FlipV { get; }
    public ReactivePropertySlim<int> ZIndex { get; }
    public ReactivePropertySlim<bool> IsSelected { get; }
    public ReactivePropertySlim<Color> Color { get; }

    public SymbolType SymbolType => _model.SymbolType;

    /// <summary>描画用の画像リソースパス</summary>
    public string ImageSource { get; }

    public SymbolViewModel(Symbol model, string imageSource, IReadOnlyReactiveProperty<double> globalScale)
    {
        _model = model;
        ImageSource = imageSource;

        Position = new ReactivePropertySlim<Point>(model.Position);
        Rotation = new ReactivePropertySlim<double>(model.Rotation);
        Scale = new ReactivePropertySlim<double>(model.Scale);
        Color = new ReactivePropertySlim<Color>(model.Color);
        
        DisplayScale = Scale.CombineLatest(globalScale, (s, g) => s * g)
                            .ToReadOnlyReactivePropertySlim();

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
