using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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

    public ReactivePropertySlim<bool> FlipH { get; }
    public ReactivePropertySlim<bool> FlipV { get; }
    public ReactivePropertySlim<int> ZIndex { get; }
    public ReactivePropertySlim<bool> IsSelected { get; }

    /// <summary>非表示フラグ（反復要素には引き継がれない）</summary>
    public ReactivePropertySlim<bool> IsHidden { get; }
    
    /// <summary>
    /// Symbol の基本色。反復コピーにも反映される。
    /// </summary>
    public ReactivePropertySlim<Color> SymbolColor { get; }

    /// <summary>
    /// ローカル色（反復に影響しない個別色オーバーライド。Transparent=未設定）。
    /// </summary>
    public ReactivePropertySlim<Color> LocalColor { get; }
    
    /// <summary>
    /// 選択状態の表示用オーバーレイ色。透明以外が設定されていると選択ハイライトとして採用する。
    /// </summary>
    public ReactivePropertySlim<Color> DisplayOverlayColor { get; }
    
    /// <summary>
    /// 最終的な表示色。優先度: DisplayOverlayColor > LocalColor > SymbolColor
    /// </summary>
    public ReadOnlyReactivePropertySlim<Color> Color { get; }

    public SymbolType SymbolType => _model.SymbolType;

    /// <summary>描画用の画像リソースパス</summary>
    public string ImageSource { get; }

    /// <summary>キャッシュ済みBitmapImage（描画用）</summary>
    public BitmapImage? CachedImage { get; }

    /// <summary>キャッシュ済みヒットテスト用BGRA32ビットマップ</summary>
    public FormatConvertedBitmap? CachedHitTestBitmap { get; }

    public SymbolViewModel(Symbol model, string imageSource,
        BitmapImage? cachedImage = null, FormatConvertedBitmap? cachedHitTestBitmap = null)
    {
        _model = model;
        ImageSource = imageSource;
        CachedImage = cachedImage;
        CachedHitTestBitmap = cachedHitTestBitmap;

        Position = new ReactivePropertySlim<Point>(model.Position);
        Rotation = new ReactivePropertySlim<double>(model.Rotation);

        FlipH = new ReactivePropertySlim<bool>(model.FlipH);
        FlipV = new ReactivePropertySlim<bool>(model.FlipV);
        ZIndex = new ReactivePropertySlim<int>(model.ZIndex);
        IsSelected = new ReactivePropertySlim<bool>(false);
        IsHidden = new ReactivePropertySlim<bool>(model.IsHidden);
        
        // Symbol の基本色
        SymbolColor = new ReactivePropertySlim<Color>(model.Color);

        // ローカル色（反復に影響しない個別色）
        LocalColor = new ReactivePropertySlim<Color>(model.LocalColor);
        
        // 選択状態ハイライト用
        DisplayOverlayColor = new ReactivePropertySlim<Color>(Colors.Transparent);

        // 表示色の決定: DisplayOverlayColor > LocalColor > SymbolColor
        Color = DisplayOverlayColor
            .CombineLatest(LocalColor, SymbolColor, (overlay, local, symbol) =>
            {
                if (overlay.A > 0) return overlay;   // 選択ハイライト
                if (local.A > 0) return local;        // ローカル色オーバーライド
                return symbol;                        // 基本色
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
        _model.Color = SymbolColor.Value;
        _model.LocalColor = LocalColor.Value;
        _model.FlipH = FlipH.Value;
        _model.FlipV = FlipV.Value;
        _model.ZIndex = ZIndex.Value;
        _model.IsHidden = IsHidden.Value;
    }

    public void Dispose()
    {
        Position.Dispose();
        Rotation.Dispose();
        FlipH.Dispose();
        FlipV.Dispose();
        ZIndex.Dispose();
        IsSelected.Dispose();
        IsHidden.Dispose();
        SymbolColor.Dispose();
        LocalColor.Dispose();
        DisplayOverlayColor.Dispose();
        Color.Dispose();
        
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
        _disposables.Clear();
    }
}
