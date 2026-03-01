using System.Windows.Media.Imaging;

namespace KnitChartEditor.Models;

/// <summary>
/// 編み図記号の種別を定義する列挙型。
/// </summary>
/// <summary>
/// 編み図記号の種別を定義する列挙型。
/// </summary>
public enum SymbolType
{
    /// <summary>くさり編み</summary>
    Chain,

    /// <summary>細編み（こま編み）</summary>
    SingleCrochet,

    /// <summary>中長編み</summary>
    HalfDoubleCrochet,

    /// <summary>引き抜き編み</summary>
    SlipStitch,

    /// <summary>長編み</summary>
    DoubleCrochet,

    /// <summary>玉編み長編み3目</summary>
    Cluster3DC,
    /// <summary>玉編み長編み4目</summary>
    Cluster4DC,
}

/// <summary>
/// 記号種別の定義情報。ツールバー表示や描画リソースの参照に使用する。
/// </summary>
public class SymbolDefinition
{
    /// <summary>記号種別</summary>
    public SymbolType SymbolType { get; }

    /// <summary>表示名</summary>
    public string DisplayName { get; }

    /// <summary>描画用の画像リソースパス（pack URI または相対パス）</summary>
    public string ImageSource { get; }

    /// <summary>キャッシュ済みBitmapImage（全シンボルで共有、Frozen）</summary>
    public BitmapImage? CachedImage { get; }

    /// <summary>ヒットテスト用のBGRA32変換済みビットマップ（キャッシュ）</summary>
    public FormatConvertedBitmap? CachedHitTestBitmap { get; }

    public SymbolDefinition(SymbolType symbolType, string displayName, string imageSource)
    {
        SymbolType = symbolType;
        DisplayName = displayName;
        ImageSource = imageSource;

        // BitmapImage をキャッシュ（Freeze して不変にすることでスレッドセーフ＆描画最適化）
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new System.Uri(imageSource);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            CachedImage = bmp;

            // ヒットテスト用 BGRA32 変換済みビットマップもキャッシュ
            var converted = new FormatConvertedBitmap(bmp, System.Windows.Media.PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            CachedHitTestBitmap = converted;
        }
        catch
        {
            // 画像読み込みエラー時は null のまま
        }
    }
}
