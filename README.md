# UI Prefab Performance Checker

![Unity](https://img.shields.io/badge/Unity-UGUI-000000?logo=unity)
![Language](https://img.shields.io/badge/Language-C%23-239120)
![License](https://img.shields.io/badge/License-MIT-blue)

Unity（UGUI）の Prefab Mode 上で、UI パフォーマンスに関する潜在的な問題を静的に検出する Editor 拡張ツールです。

## 開発背景・目的

UI のパフォーマンス改善では、不要な Raycast Target、複雑なレイアウト構成、不要な描画処理など、Prefab の設定段階で確認できる項目が数多くあります。

これらを手動で確認する場合、Prefab の規模が大きくなるにつれて、確認作業に時間がかかり、設定の見落としも発生しやすくなります。

そこで、UI のパフォーマンス調査や Prefab レビューにおける確認作業の効率化と、潜在的な問題の早期発見を目的として、本ツールを開発しました。

## スクリーンショット

![UI Prefab Performance Checker](./docs/screenshot.png)

## 主な機能

- **Prefab Mode との連携**  
  現在開いている Prefab をワンクリックでスキャンします。非アクティブなノードもチェック対象に含め、Prefab の切り替え時には検出結果を自動的にリセットします。

- **UI パフォーマンスチェック**  
  Raycast、Layout、Rendering、Text、Hierarchy など、UI パフォーマンスに影響する可能性がある設定を検出します。

- **重要度別の表示・フィルタリング**  
  検出結果を Review、Warning、Info の3段階に分類し、色分けして表示します。重要度による絞り込みも可能です。

- **対象ノードへのナビゲーション**  
  検出結果をクリックすると、Hierarchy 上の対象 GameObject を選択・ハイライトします。

- **非破壊の静的解析**  
  Prefab やコンポーネントの設定を自動変更せず、チェック結果のみを表示します。

## 重要度

| 重要度 | 表示色 | 説明 |
| :--- | :--- | :--- |
| Review | Red | 優先的に確認すべき設定や構成 |
| Warning | Yellow | パフォーマンスに影響する可能性がある項目 |
| Info | White | 最適化を検討する際の参考情報 |

重要度は確認の優先順位を示すものであり、実際のパフォーマンス負荷を示すものではありません。

## チェック項目一覧

| カテゴリ | ルール名 | 検出内容 |
| :--- | :--- | :--- |
| Raycast | Unnecessary Raycast Target | 対象ノードおよび Prefab 内の祖先ノードに明確なイベント処理コンポーネントが見つからない Graphic の Raycast Target |
| Raycast | Redundant Raycast Target | 祖先ノードにも Raycast Target が存在する場合の、子ノードにおける潜在的に不要な Raycast Target |
| Canvas | Graphic Raycaster | 自身に所属する Raycast Target が見つからない Canvas 上の GraphicRaycaster |
| Layout | Nested Layout Group | 複数の LayoutGroup がネストされている構成 |
| Layout | Layout + Content Size Fitter | 同一ノード上での LayoutGroup と ContentSizeFitter の併用 |
| Layout | Parent Layout + Fitter | 親 LayoutGroup と子 ContentSizeFitter によるサイズ制御の競合リスク |
| Rendering | Stencil Mask | RectMask2D への置き換えを検討できる Mask の使用 |
| Rendering | Shadow / Outline | 頂点数を増加させる従来の UGUI Shadow / Outline の使用 |
| Rendering | Sprite Mesh | Image の Simple モードにおける Use Sprite Mesh の有効化 |
| Text | Text Best Fit | UGUI Text の Best Fit の有効化 |
| Text | TMP Auto Size | TextMeshPro の Auto Size の有効化 |
| Hierarchy | Deep Hierarchy | 階層深度が設定された閾値に達しているノード（デフォルト：12） |

## 導入方法

1. 本リポジトリをダウンロードします。
2. `Editor` フォルダ内の `UIPrefabPerformanceChecker.cs` を、Unity プロジェクトの `Assets/Editor/` 配下に配置します。
3. Unity Editor に戻り、スクリプトのコンパイルが完了することを確認します。

配置例：

    Assets/
    └── Editor/
        ├── UIPrefabPerformanceChecker.cs
        └── UIPrefabPerformanceChecker.cs.meta

## 使い方

1. チェック対象の UI Prefab を Prefab Mode で開きます。
2. Unity Editor の上部メニューから以下の項目を選択します。

       Tools > UI > Prefab Performance Checker

3. `Scan Current Prefab` ボタンをクリックします。
4. 検出結果が重要度順に表示されます。
5. 検出項目をクリックすると、Hierarchy 上の対象ノードに移動できます。
6. Prefab の設定を変更した後は、再度スキャンを実行して結果を確認します。

## 実装上の工夫

### 1. Prefab Stage API による対象の取得

`PrefabStageUtility.GetCurrentPrefabStage()` を利用し、現在 Prefab Mode で編集中の Prefab を取得しています。

チェック対象を現在の Prefab に限定することで、シーン全体を検索する必要がなく、編集中の UI に対して効率的にチェックを実行できます。

### 2. コンポーネントの継承関係を利用した判定

`Graphic` や `LayoutGroup` などの基底クラスを利用することで、複数種類の UI コンポーネントを共通の処理でチェックしています。

例えば、Graphic を取得することで、Image、Text、TextMeshProUGUI などを個別に判定する必要がなくなります。

また、`IEventSystemHandler` を利用することで、標準の UI コンポーネントだけでなく、独自のイベント処理コンポーネントも判定対象に含めています。

### 3. 親階層を考慮したチェック

対象ノードのコンポーネントだけでなく、Transform の親階層を探索することで、以下のような構成を検出しています。

- 親階層のイベント処理コンポーネント
- Raycast Target の潜在的な重複
- LayoutGroup のネスト構成
- Prefab の階層深度

単一のコンポーネント設定だけではなく、ノード間の関係も考慮したチェックを行っています。

### 4. GameObject の参照を利用したノード選択

検出結果には対象 GameObject の参照を保持しています。

ノード名による再検索を行わず、`Selection.activeGameObject` と `EditorGUIUtility.PingObject()` を使用することで、同名のノードが存在する場合でも対象を直接選択できます。

### 5. TextMeshPro への直接依存の排除

TMPro 名前空間を直接参照せず、型情報の取得と `SerializedObject` を利用して Auto Size の設定を確認しています。

これにより、TextMeshPro が導入されていない環境でも、TextMeshPro への直接参照によるコンパイルエラーを回避できます。

### 6. エディタの再描画負荷への配慮

`OnInspectorUpdate()` による定期的な再描画ではなく、以下のイベントを利用したイベント駆動型の更新処理を採用しています。

- `PrefabStage.prefabStageOpened`
- `PrefabStage.prefabStageClosing`
- `EditorApplication.hierarchyChanged`

Prefab や Hierarchy の状態が変化した際に再描画を要求することで、不要な再描画処理を抑えています。

また、`OnEnable()` でイベントを登録し、`OnDisable()` で解除することで、不要なイベント登録が残らないようにしています。

### 7. チェック処理の分離

スキャン処理と各チェック処理を分離し、カテゴリごとにメソッドを定義しています。

    ScanCurPrefab()
    ├── CheckRaycast()
    ├── CheckCanvas()
    ├── CheckLayout()
    ├── CheckRendering()
    ├── CheckText()
    └── CheckHierarchyDepth()

これにより、チェックルールの追加や変更が容易になり、コードの可読性と保守性の向上につながります。

## 使用技術

| 項目 | 技術 |
| :--- | :--- |
| 開発言語 | C# |
| UI システム | Unity UGUI |
| エディタ拡張 | EditorWindow / IMGUI |
| Prefab 操作 | PrefabStageUtility / PrefabStage |
| コンポーネント解析 | GetComponent / GetComponentsInChildren |
| プロパティ取得 | SerializedObject / SerializedProperty |
| ノード選択 | Selection / EditorGUIUtility |
| 更新処理 | Event-driven |

## 制約事項

本ツールは静的解析による一次チェックを目的としており、実行時のパフォーマンスを直接計測するものではありません。

- Canvas Rebuild、Draw Call、Overdraw、GC Alloc などの実際の負荷は計測対象外です。
- 実行時に動的生成される UI や、動的に追加されるイベント処理は検出対象外です。
- Prefab 外部の Canvas 構成やイベント処理は判定対象外です。
- UI の更新頻度や実行時の利用状況までは判断できません。
- チェックルールや階層深度の閾値は、最適化を検討するための目安です。
- TextMeshPro の内部プロパティを参照するため、パッケージのバージョン変更によって対応が必要になる場合があります。

検出された項目が必ずしもパフォーマンス上の問題になるとは限りません。

実際の最適化を行う際は、UI の仕様や使用状況を考慮し、Unity Profiler や Frame Debugger などを利用して確認する必要があります。

## 今後の改善予定

- [ ] Texture Import Settings のチェック
  - Read/Write Enabled
  - Mip Maps
  - Texture Size
  - Compression Settings
- [ ] Sprite Atlas の使用状況チェック
- [ ] UI Material の使用状況チェック
- [ ] チェックルールの有効・無効設定
- [ ] チェック閾値のカスタマイズ
- [ ] 複数 Prefab の一括スキャン
- [ ] チェック結果の CSV 出力
- [ ] Undo に対応した安全な設定修正機能

## ライセンス

本プロジェクトは [MIT License](./LICENSE) のもとで公開されています。

## Author

**BaiyuLab**

- GitHub: [baiyulab](https://github.com/baiyulab)
