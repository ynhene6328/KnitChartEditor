# 編み図描画補助ツール  
WPFアプリケーション 構造設計資料（MVVM + ReactiveProperty）

---

## 1. 目的

本アプリケーションは、編み物の編み図を作成・編集するための補助ツールである。

- 下絵となる画像を配置する
- その上に編み図記号（Symbol）を配置する
- 記号を円形に反復表示することで、円形編みの編み図作成を支援する
- 将来的に往復編み用の反復（長方形の隣接反復）を追加することを想定する

本設計では **特別な外部描画ライブラリは使用せず、WPF標準の Canvas を用いる**。

---

## 2. アーキテクチャ方針

- UIアーキテクチャ：MVVM
- 状態管理：ReactiveProperty
- 描画方式：Canvas + ItemsControl
- 永続化：テキストベースの独自フォーマットを想定

---

## 3. 全体構造（View / ViewModel）

### 3.1 View構造（概念）

```
EditorView
└─ ItemsControl（Layers）
   ├─ ImageLayerView
   │   └─ Canvas
   │       └─ Image
   ├─ RepeatPreviewLayerView（仮想コピー表示）
   │   └─ Canvas
   │       └─ 仮想Symbol描画（実体の背面に表示）
   └─ SymbolLayerView（実体編集）
       └─ Canvas
           └─ ItemsControl（Symbols）

```

- 各レイヤーは独立した Canvas を持つ
- レイヤーの重なり順は ItemsControl の順序で制御する

---

### 3.2 ViewModel構造（概要）

```
EditorViewModel
 ├─ Layers : ObservableCollection<LayerViewModel>
 ├─ SelectedTool
 └─ SelectedSymbolType
```

---

## 4. レイヤー設計

### 4.1 LayerViewModel（基底クラス）

全てのレイヤーに共通するプロパティを持つ。

- IsVisible : ReactiveProperty<bool>
- ZIndex : ReactiveProperty<int>

※ ユーザー操作として「最前面へ移動」「最背面へ移動」のみを提供し、
   ZIndex の詳細な数値管理は行わない（基本は配置順）。

---

### 4.2 ImageLayer

#### ImageLayerViewModel

- ImagePath : ReactiveProperty<string>
- Position : ReactiveProperty<Point>
- Scale : ReactiveProperty<double>
- Opacity : ReactiveProperty<double>

#### 役割

- 編み物の写真やスキャン画像を下絵として表示する
- 編集の基準となる参照画像を提供する

---

### 4.3 SymbolLayer

#### SymbolLayerViewModel

- Symbols : ObservableCollection<SymbolViewModel>

#### 役割

- 実体としての編み図記号（Symbol）を管理する
- ユーザーが直接編集する対象

---

## 5. Symbol設計

### 5.1 SymbolViewModel

1つの編み図記号を表す。

- Position : ReactiveProperty<Point>
- Rotation : ReactiveProperty<double>
- Scale : ReactiveProperty<double>
- FlipH : ReactiveProperty<bool>
- FlipV : ReactiveProperty<bool>
- DrawingResource（PathGeometry / Image 等）

### 5.2 表示ルール

- TransformGroup による変換を行う  
  （Scale → Flip → Rotate → Translate の順）
- Symbol は常に「実体」として1つだけ存在する

---

## 6. 反復（円形編み）設計

### 6.1 基本方針

- 円形反復は「扇形領域」を回転コピーすることで表現する
- 編み目の増減などのアルゴリズム的処理は行わない
- 見た目の反復表示に限定する

---

### 6.2 Repeat（円形）データ構造（概要）

Repeat は Symbol を参照するのみで、実体は持たない。

- TargetLayerId : string（反復対象のシンボルレイヤー ID）
- Region : AnnularSectorRegion
  - Center : Point
  - StartAngle : double
  - SweepAngle : double（この角度で 360° を分割して反復表示する）
  - InnerRadius : double
  - OuterRadius : double
- IncludeOriginal : bool

※ 反復対象の Symbol は、指定レイヤー上の Region 内に
   含まれるすべてのシンボルが自動的に選択される。

---

### 6.3 表示上の扱い

- 反復結果は「仮想コピー」として描画する
- 仮想コピーは編集不可
- 編集は常に元の Symbol に対して行う

---

## 7. Symbolの所属管理に関する方針

- Symbol は常に単一の実体として存在する
- Repeat は Symbol を参照するだけ
- 仮想コピーは表示専用であり、直接編集しない

この前提により、現段階では Symbol の所属管理を明示的に設計しない。

---

## 8. 将来拡張（往復編み反復）

- 長方形領域を横方向または縦方向に隣接して反復する方式
- 円形反復と同様に「仮想コピー表示」とする
- Repeat の種類を追加する形で、既存データ構造に無理なく統合可能

現段階では具体設計は行わない。

---

## 9. 描画・操作に関する補足

- 描画はすべて Canvas 上で行う
- マウス操作は View 側で取得し、ViewModel を更新する
- View は ViewModel の状態変化に追従するのみとする

---

## 10. 本設計の特徴まとめ

- WPF標準機能のみで実現可能
- MVVMとReactivePropertyに適した構造
- レイヤー・記号・反復の責務が明確
- 将来拡張（往復編み反復、反復展開等）に対応可能

---

