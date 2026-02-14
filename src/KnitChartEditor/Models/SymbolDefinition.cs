namespace KnitChartEditor.Models;

/// <summary>
/// 編み図記号の種別を定義する列挙型。
/// </summary>
public enum SymbolType
{
    /// <summary>表目（ニット）</summary>
    Knit,

    /// <summary>裏目（パール）</summary>
    Purl,

    /// <summary>かけ目（ヤーンオーバー）</summary>
    YarnOver,

    /// <summary>左上2目一度</summary>
    Knit2Together,

    /// <summary>右上2目一度</summary>
    SlipSlipKnit,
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

    /// <summary>描画用のパスジオメトリデータ（SVG path data 相当）</summary>
    public string PathData { get; }

    public SymbolDefinition(SymbolType symbolType, string displayName, string pathData)
    {
        SymbolType = symbolType;
        DisplayName = displayName;
        PathData = pathData;
    }
}
