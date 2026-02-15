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
    
    /// <summary>
    /// Symbol の色。将来的にはユーザーが変更可能にする予定。
    /// </summary>
    public ReactivePropertySlim<Color> SymbolColor { get; }
    
    /// <summary>
    /// 表示用のオーバーレイ色。透明以外が設定されていると、その色をそのまま表示色として採用する。
    /// 既定値は黄色。
    /// </summary>
    public ReactivePropertySlim<Color> DisplayOverlayColor { get; }
    
    /// <summary>
    /// 表示用の色。DisplayOverlayColorが透明以外なら採用し、
    /// 透明ならSymbolColorを使用する。
    /// </summary>
    public ReadOnlyReactivePropertySlim<Color> Color { get; }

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
        
        DisplayScale = Scale.CombineLatest(globalScale, (s, g) => s * g)
                            .ToReadOnlyReactivePropertySlim();

        FlipH = new ReactivePropertySlim<bool>(model.FlipH);
        FlipV = new ReactivePropertySlim<bool>(model.FlipV);
        ZIndex = new ReactivePropertySlim<int>(model.ZIndex);
        IsSelected = new ReactivePropertySlim<bool>(false);
        
        // Symbol の色（将来的にはユーザーが変更可能）
        SymbolColor = new ReactivePropertySlim<Color>(model.Color);
        
        // 表示用オーバーレイ色
        DisplayOverlayColor = new ReactivePropertySlim<Color>(Colors.Transparent);

        // Color は DisplayOverlayColor が透明以外なら採用し、透明ならSymbolColorを使用
        Color = DisplayOverlayColor
            .CombineLatest(SymbolColor, (overlay, symbolColor) =>
            {
                // オーバーレイ色が透明でなければ、その色をそのまま採用
                if (overlay.A > 0)
                {
                    return overlay;
                }
                return symbolColor;
            })
            .ToReadOnlyReactivePropertySlim();
    }

    private readonly List<System.IDisposable> _disposables = [];

    /// <summary>
    /// ViewModel の状態を Model に反映する。
    /// </summary>
    public void SyncToModel()
    {
        _model.Position = Position.Value;
        _model.Rotation = Rotation.Value;
        _model.Scale = Scale.Value;
        _model.Color = SymbolColor.Value;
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
        SymbolColor.Dispose();
        DisplayOverlayColor.Dispose();
        Color.Dispose();
        
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
        _disposables.Clear();
    }
}
