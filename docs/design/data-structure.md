# 内部データ構造設計  
(data-structure.md)

---

## 1. 目的

本資料は、KnitChartEditor における  
**編み図データの内部表現**を定義することを目的とする。

- WPF / MVVM 構成と整合すること
- テキスト形式でのファイル保存を前提とすること
- 円形反復（編み図の視覚的反復）に対応できること
- 将来の機能拡張に耐えられること

---

## 2. 基本方針

- 描画対象はすべて **明示的なデータ構造**として保持する
- 描画結果（反復後の表示など）は **仮想的に生成**する
- 実体データと表示結果を混在させない
- 編集可能な対象は「実体データ」のみとする

---

## 3. データ構造の全体像

```
Document
 ├─ Layers
 │   ├─ ImageLayer
 │   └─ SymbolLayer
 ├─ Symbols
 └─ Repeats
```

---

## 4. Document

編み図1作品を表すルート要素。

### 主な役割

- 全データの所有者
- ファイル保存・読み込みの単位

---

## 5. Layer

### 5.1 概要

Layer は描画順・表示制御のための論理的なグループである。

### 5.2 共通プロパティ（概念）

- id
- type（Image / Symbol / RepeatPreview 等）
- is_visible
- z_index

---

### 5.3 ImageLayer

#### 役割

- 下絵画像を表示する
- 編み図作成時の参照用

#### 主なプロパティ

- image_path
- position (x, y)
- scale
- opacity

---

### 5.4 SymbolLayer

#### 役割

- 実体としての編み図記号（Symbol）を保持する

#### 主なプロパティ

- symbol_ids : Symbol の参照リスト

---

## 6. Symbol

### 6.1 概要

Symbol は **編み図記号の実体**を表す。

- 常に1つの実体として存在する
- 複数の Repeat から参照されることがある

---

### 6.2 主なプロパティ

- id
- position (x, y)
- z_index (描画順序、大きいほど手前)
- rotation
- scale
- flip_h
- flip_v
- drawing_resource（PathGeometry 等）

---

### 6.3 設計上のルール

- Symbol は Layer によって表示順を管理される
- Symbol 自体は反復や複製の概念を持たない

---

## 7. Repeat（反復）

### 7.1 概要

Repeat は Symbol を **参照して反復表示するための定義**である。

- Repeat 自体は描画実体を持たない
- 表示結果は仮想的に生成される

---

### 7.2 共通設計方針

- Repeat は Symbol の id を参照する
- 仮想コピーは編集不可
- 編集は常に元の Symbol に対して行う

---

## 8. Symbolの所属管理に関する考え方

- Symbol は常に単一の実体として存在する
- Repeat は Symbol を所有せず、参照のみを行う
- 仮想コピーは一切データとして保持しない

この前提により、  
現段階では Symbol の所属管理を明示的な構造として持たない。

---

## 9. 将来拡張に対する耐性

- Repeat の種類を増やすことで
  - 円形反復
  - 往復編み用の長方形反復
  を追加可能
- Symbol / Layer / Document の構造は変更不要

---

