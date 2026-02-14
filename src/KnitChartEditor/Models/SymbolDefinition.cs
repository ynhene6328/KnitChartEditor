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

    public SymbolDefinition(SymbolType symbolType, string displayName, string imageSource)
    {
        SymbolType = symbolType;
        DisplayName = displayName;
        ImageSource = imageSource;
    }
}
