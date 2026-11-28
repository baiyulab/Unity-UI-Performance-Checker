# UI Prefab Performance Checker

![Unity](https://img.shields.io/badge/Unity-UGUI-000000?logo=unity)
![Language](https://img.shields.io/badge/Language-C%23-239120)
![License](https://img.shields.io/badge/License-MIT-blue)

Unity（UGUI）の Prefab Mode 上で、UI パフォーマンスに関する潜在的な問題を静的に検出する Editor 拡張ツールです。

UI のパフォーマンス調査や Prefab レビューにおける確認作業の効率化と、設定の見落とし防止を目的として開発しました。

## スクリーンショット

![UI Prefab Performance Checker](./docs/screenshot.png)

## 主な機能

- 現在開いている Prefab をワンクリックでスキャン
- 非アクティブな UI ノードもチェック対象に含める
- 検出結果を Review（赤）、Warning（黄）、Info（白）の3段階で分類・表示
- 重要度によるフィルタリング
- 検出項目をクリックして Hierarchy 上の対象ノードを選択・ハイライト
- Prefab 切り替え時の検出結果の自動リセット
- Prefab の設定を変更しない非破壊の静的解析

## チェック項目一覧

| カテゴリ | ルール名 | 検出内容 |
| :--- | :--- | :--- |
| Raycast | Unnecessary Raycast Target | 対象ノードおよび Prefab 内の祖先ノードに明確なイベント処理コンポーネントが見つからない Graphic の Raycast Target |
| Raycast | Redundant Raycast Target | 祖先ノードにも Raycast Target が存在する場合の潜在的に不要な Raycast Target |
| Canvas | Graphic Raycaster | 所属する Graphic に Raycast Target が見つからない Canvas 上の GraphicRaycaster |
| Layout | Nested Layout Group | 複数の LayoutGroup がネストされている構成 |
| Layout | Layout + Content Size Fitter | 同一ノード上での LayoutGroup と ContentSizeFitter の併用 |
| Layout | Parent Layout + Fitter | 親 LayoutGroup と子 ContentSizeFitter によるサイズ制御の競合リスク |
| Rendering | Stencil Mask | RectMask2D への置き換えを検討できる Mask の使用 |
| Rendering | Shadow / Outline | 頂点数を増加させる従来の UGUI Shadow / Outline の使用 |
| Rendering | Sprite Mesh | Image の Simple モードにおける Use Sprite Mesh の有効化 |
| Text | Text Best Fit | UGUI Text の Best Fit の有効化 |
| Text | TMP Auto Size | TextMeshPro の Auto Size の有効化 |
| Hierarchy | Deep Hierarchy | 階層深度が設定された閾値に達しているノード（デフォルト：12） |

## 導入方法・使い方

**動作確認環境：Unity 2023.2.22f1**

1. `UIPrefabPerformanceChecker.cs` を Unity プロジェクトの `Assets/Editor/` 配下に配置します。
2. チェック対象の UI Prefab を Prefab Mode で開きます。
3. Unity Editor の上部メニューから以下の項目を選択します。

       Tools > UI > Prefab Performance Checker

4. `Scan Current Prefab` ボタンをクリックします。
5. 検出結果を確認し、対象項目をクリックして該当ノードを選択します。
6. Prefab の設定を変更した後は、再度スキャンを実行します。

## 実装上の工夫

### コンポーネントの継承関係とインターフェースを利用した判定

`Graphic` や `LayoutGroup` などの基底クラスを利用することで、複数種類の UI コンポーネントを共通の処理で判定しています。

また、`IEventSystemHandler` を利用することで、標準の UI コンポーネントだけでなく、独自のイベント処理コンポーネントも判定対象に含めています。

### 親階層を考慮したチェック

対象ノードのコンポーネントだけでなく、Transform の親階層も探索しています。

これにより、Raycast Target の潜在的な重複や LayoutGroup のネスト構成など、単一のノードだけでは判断できない設定を検出しています。

### TextMeshPro への直接依存の排除

TMPro 名前空間を直接参照せず、型情報と `SerializedObject` を利用して Auto Size の設定を取得しています。

これにより、TextMeshPro が導入されていない環境でも、TextMeshPro への直接参照によるコンパイルエラーを回避できます。

### イベント駆動によるエディタの再描画

`OnInspectorUpdate()` による定期的な再描画を避け、以下のイベントを利用して必要に応じて再描画を行っています。

- `PrefabStage.prefabStageOpened`
- `PrefabStage.prefabStageClosing`
- `EditorApplication.hierarchyChanged`

また、`OnEnable()` でイベントを登録し、`OnDisable()` で解除しています。

## 制約事項

- 重要度は確認の優先順位を示すものであり、実際のパフォーマンス負荷を示すものではありません。
- 本ツールは静的解析を目的としており、Canvas Rebuild、Draw Call、Overdraw、GC Alloc などの実行時の負荷は計測対象外です。
- 実行時に生成される UI や、Prefab 外部の Canvas 構成・イベント処理は判定対象外です。
- 検出結果は最適化の判断材料であり、すべての項目が修正を必要とするわけではありません。
- TextMeshPro の内部プロパティを参照しているため、パッケージのバージョン変更によって対応が必要になる場合があります。

実際のパフォーマンス改善については、UI の仕様や使用状況を考慮し、Unity Profiler や Frame Debugger などを利用して確認する必要があります。

## License

[MIT License](./LICENSE)

## Author

[BaiyuLab](https://github.com/baiyulab)
