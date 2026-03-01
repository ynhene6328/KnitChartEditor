using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using KnitChartEditor.Models;
using Reactive.Bindings;

namespace KnitChartEditor.ViewModels;

public class RepeatViewModel : IDisposable
{
    private readonly Repeat _model;
    private readonly Func<IEnumerable<SymbolViewModel>> _getSymbolsFunc;
    
    public string Id => _model.Id;
    
    // Geometry coordinates for bindings
    public ReactivePropertySlim<Point> Center { get; }
    public ReactivePropertySlim<double> StartAngle { get; }
    public ReactivePropertySlim<double> SweepAngle { get; }
    public ReactivePropertySlim<int> Divisions { get; }
    public ReactivePropertySlim<double> InnerRadius { get; }
    public ReactivePropertySlim<double> OuterRadius { get; }
    
    // 選択状態
    public ReactivePropertySlim<bool> IsSelected { get; }

    /// <summary>
    /// UIに表示するためのガイドライン（扇形）のPathGeometry
    /// </summary>
    public ReactivePropertySlim<Geometry> GuideGeometry { get; }

    /// <summary>この反復が属するレイヤーがアクティブかどうか</summary>
    public ReactivePropertySlim<bool> IsActiveLayer { get; }

    /// <summary>
    /// 生成された仮想シンボルのコレクション
    /// </summary>
    public ObservableCollection<VirtualSymbolViewModel> VirtualSymbols { get; } = new();

    public RepeatViewModel(Repeat model, Func<IEnumerable<SymbolViewModel>> getSymbolsFunc, bool isActiveLayer = false)
    {
        _model = model;
        _getSymbolsFunc = getSymbolsFunc;
        IsActiveLayer = new ReactivePropertySlim<bool>(isActiveLayer);

        if (_model.Source.Region is not AnnularSectorRegion region)
        {
            region = new AnnularSectorRegion
            {
                Center = new Point(400, 400),
                StartAngle = 0,
                SweepAngle = 30, // デフォルト30度
                InnerRadius = 0,
                OuterRadius = 1000
            };
            _model.Source.Region = region;
        }

        Center = new ReactivePropertySlim<Point>(region.Center);
        StartAngle = new ReactivePropertySlim<double>(region.StartAngle);
        SweepAngle = new ReactivePropertySlim<double>(region.SweepAngle);
        
        int initialDivisions = (int)Math.Round(360.0 / (region.SweepAngle > 0 ? region.SweepAngle : 1));
        if (initialDivisions < 1) initialDivisions = 1;
        Divisions = new ReactivePropertySlim<int>(initialDivisions);

        InnerRadius = new ReactivePropertySlim<double>(region.InnerRadius);
        OuterRadius = new ReactivePropertySlim<double>(region.OuterRadius);

        IsSelected = new ReactivePropertySlim<bool>(false);
        GuideGeometry = new ReactivePropertySlim<Geometry>(new PathGeometry());

        // パラメータが変更されたらモデルを更新し、仮想シンボルを再生成
        Center.Subscribe(v => { region.Center = v; UpdateVirtualSymbols(); });
        StartAngle.Subscribe(v => { region.StartAngle = v; UpdateVirtualSymbols(); });
        SweepAngle.Subscribe(v => { region.SweepAngle = v; UpdateVirtualSymbols(); });
        Divisions.Subscribe(v => { 
            if (v > 0) SweepAngle.Value = 360.0 / v; 
        });
        InnerRadius.Subscribe(v => { region.InnerRadius = v; UpdateVirtualSymbols(); });
        OuterRadius.Subscribe(v => { region.OuterRadius = v; UpdateVirtualSymbols(); });
        
        // 監視対象レイヤーのシンボル変更を検知して更新
        if (getSymbolsFunc() is System.Collections.Specialized.INotifyCollectionChanged collectionChanged)
        {
            collectionChanged.CollectionChanged += (s, e) => UpdateVirtualSymbols();
        }

        // 初期化：ガイドラインなどを描画するために一回実行
        UpdateVirtualSymbols();
    }

    /// <summary>
    /// 現在の対象レイヤーのシンボルを用いて、仮想コピーを生成し直す。
    /// （シンボルの移動・追加・削除時、または自らのパラメータ変更時に呼ばれる）
    /// </summary>
    public void UpdateVirtualSymbols(bool? isActiveLayer = null)
    {
        if (isActiveLayer.HasValue)
            IsActiveLayer.Value = isActiveLayer.Value;

        VirtualSymbols.Clear();
        if (!_model.Enabled || _model.Source.Region is not AnnularSectorRegion region) return;

        // シンボルの有無に関わらず、毎回ガイドラインを更新する
        UpdateGuideGeometry(region);

        var symbols = _getSymbolsFunc();
        if (symbols == null) return;

        var sweep = region.SweepAngle;
        if (sweep <= 0) return;

        // 反復回数 （例: 30度なら360/30-1 = 11回）
        int repeatCount = (int)(360 / sweep) - 1; 

        if (repeatCount <= 0) return;

        foreach (var symbol in symbols)
        {
            // Positionは中心座標
            var centerPos = symbol.Position.Value;
            
            double dx = centerPos.X - region.Center.X;
            double dy = centerPos.Y - region.Center.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            
            // 半径判定
            if (distance < region.InnerRadius || (region.OuterRadius > 0 && distance > region.OuterRadius))
                continue;

            // 角度判定 (0 ~ 360度に正規化)
            double angleRad = Math.Atan2(dy, dx);
            double angleDeg = angleRad * 180 / Math.PI;
            if (angleDeg < 0) angleDeg += 360; 

            // Regionの開始角度を 0 ~ 360度に正規化
            double start = region.StartAngle % 360;
            if (start < 0) start += 360;

            // 相対角度を計算して、扇形の範囲内か判定
            double relativeAngle = angleDeg - start;
            if (relativeAngle < 0) relativeAngle += 360;

            if (relativeAngle > sweep)
                continue; // 扇形の外側なのでコピー対象外

            // 扇形の内側なら、指定された反復回数だけコピーを配置
            for (int i = 1; i <= repeatCount; i++)
            {
                double rotationDegrees = sweep * i;
                double rotationRad = rotationDegrees * Math.PI / 180;
                
                // 中心を軸に回転（シンボルの座標も中心）
                double newX = region.Center.X + (centerPos.X - region.Center.X) * Math.Cos(rotationRad) - (centerPos.Y - region.Center.Y) * Math.Sin(rotationRad);
                double newY = region.Center.Y + (centerPos.X - region.Center.X) * Math.Sin(rotationRad) + (centerPos.Y - region.Center.Y) * Math.Cos(rotationRad);

                var vtSymbol = new VirtualSymbolViewModel(symbol, new Point(newX, newY), rotationDegrees, IsActiveLayer.Value);
                VirtualSymbols.Add(vtSymbol);
            }
        }
    }

    private void UpdateGuideGeometry(AnnularSectorRegion region)
    {
        var geom = new PathGeometry();
        var center = region.Center;
        double radius = region.OuterRadius > 0 && region.OuterRadius < 2000 ? region.OuterRadius : 800; // 無限大(上限なし)の場合は画面サイズ程度で描画
        
        // 開始角度の点
        double startRad = region.StartAngle * Math.PI / 180;
        Point startPoint = new Point(center.X + radius * Math.Cos(startRad), center.Y + radius * Math.Sin(startRad));

        // 終了角度の点
        double sweep = region.SweepAngle;
        double endRad = (region.StartAngle + sweep) * Math.PI / 180;
        Point endPoint = new Point(center.X + radius * Math.Cos(endRad), center.Y + radius * Math.Sin(endRad));

        // ArcSegment を含むパス
        var figure = new PathFigure
        {
            StartPoint = center,
            IsClosed = true,
            IsFilled = false
        };
        figure.Segments.Add(new LineSegment(startPoint, true));
        figure.Segments.Add(new ArcSegment(endPoint, new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true));
        
        geom.Figures.Add(figure);
        GuideGeometry.Value = geom;
    }

    public void Dispose()
    {
        Center.Dispose();
        StartAngle.Dispose();
        SweepAngle.Dispose();
        Divisions.Dispose();
        InnerRadius.Dispose();
        OuterRadius.Dispose();
        IsSelected.Dispose();
        GuideGeometry.Dispose();
        IsActiveLayer.Dispose();
    }
}
