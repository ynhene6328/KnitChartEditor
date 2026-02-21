using System.Text.Json.Serialization;
using System.Windows;

namespace KnitChartEditor.Models;

/// <summary>
/// 反復の種別。
/// </summary>
public enum RepeatType
{
    /// <summary>円形（扇形）反復</summary>
    CircularSector,
}

/// <summary>
/// Region の種別。
/// </summary>
public enum RegionType
{
    /// <summary>円環扇形</summary>
    AnnularSector,
}

/// <summary>
/// 「どこを反復するか」を定義する領域構造の基底クラス。
/// </summary>
[JsonDerivedType(typeof(AnnularSectorRegion), typeDiscriminator: "annular")]
public abstract class RegionBase
{
    public abstract RegionType RegionType { get; }
}

/// <summary>
/// 円環扇形リージョン。円形反復の対象領域を定義する。
/// </summary>
public class AnnularSectorRegion : RegionBase
{
    public override RegionType RegionType => RegionType.AnnularSector;

    /// <summary>円形反復の中心点</summary>
    public Point Center { get; set; }

    /// <summary>扇形の開始角度（度数法）</summary>
    public double StartAngle { get; set; }

    /// <summary>
    /// 扇形の中心角（度数法）。
    /// この値を基準に反復回数・角度ステップを内部的に算出する。
    /// </summary>
    public double SweepAngle { get; set; }

    /// <summary>内側半径（円環の内径）</summary>
    public double InnerRadius { get; set; }

    /// <summary>外側半径（円環の外径）</summary>
    public double OuterRadius { get; set; }
}

/// <summary>
/// 反復の対象を定義する構造。
/// 指定レイヤー上の、Region 内に含まれるすべてのシンボルが反復対象となる。
/// </summary>
public class RepeatSource
{
    /// <summary>反復対象となるシンボルが存在するレイヤーの ID</summary>
    public string TargetLayerId { get; set; } = string.Empty;

    /// <summary>反復対象の空間領域</summary>
    public RegionBase? Region { get; set; }
}

/// <summary>
/// 円形反復のパラメータ。
/// </summary>
public class CircularSectorRepeatParameters
{
    /// <summary>元の扇形パターンを反復結果に含めるかどうか</summary>
    public bool IncludeOriginal { get; set; } = true;
}

/// <summary>
/// 反復表示のための定義。Symbol を参照して仮想コピーを生成する。
/// Repeat 自体は描画実体を持たない。
/// </summary>
public class Repeat
{
    /// <summary>一意識別子</summary>
    public string Id { get; private set; }

    /// <summary>反復の種別</summary>
    public RepeatType RepeatType { get; set; }

    /// <summary>反復の有効/無効</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>反復の対象定義</summary>
    public RepeatSource Source { get; set; } = new();

    /// <summary>円形反復パラメータ</summary>
    public CircularSectorRepeatParameters Parameters { get; set; } = new();

    public Repeat(string id, RepeatType repeatType)
    {
        Id = id;
        RepeatType = repeatType;
    }

    // JSONデシリアライズ用
    public Repeat() { Id = string.Empty; }
}
