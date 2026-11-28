using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class UIPrefabPerformanceChecker : EditorWindow
{
    private enum Severity { Info, Warning, Review }
    private sealed class Issue
    {
        public GameObject Target;
        public Severity Level;
        public string Rule, Message, Path;
    }

    private readonly List<Issue> issues = new List<Issue>();
    private GameObject scannedRoot;
    private Vector2 scroll;
    private GUIStyle buttonStyle;
    private int nodeCount, filter;
    private bool isScanned;
    private const int DepthThreshold = 12;

    [MenuItem("Tools/UI/Prefab Performance Checker")]
    private static void Open()
    {
        GetWindow<UIPrefabPerformanceChecker>("UI Performance");
    }

    private void OnEnable()
    {
        EditorApplication.hierarchyChanged += Repaint;
        PrefabStage.prefabStageOpened += OnPrefabStageChanged;
        PrefabStage.prefabStageClosing += OnPrefabStageChanged;
    }

    private void OnDisable()
    {
        EditorApplication.hierarchyChanged -= Repaint;
        PrefabStage.prefabStageOpened -= OnPrefabStageChanged;
        PrefabStage.prefabStageClosing -= OnPrefabStageChanged;
    }

    private void OnPrefabStageChanged(PrefabStage stage)
    {
        Repaint();
    }

    private void OnGUI()
    {
        var curPrefab = PrefabStageUtility.GetCurrentPrefabStage();
        var scanRoot = curPrefab != null ? curPrefab.prefabContentsRoot : null;

        // Prefab 切り替え時にチェック結果をクリア
        if (scanRoot != scannedRoot)
        {
            issues.Clear();
            isScanned = false;
            nodeCount = 0;
            scannedRoot = scanRoot;
        }

        EditorGUILayout.LabelField("UI Prefab Performance Checker", EditorStyles.boldLabel);

        if (scanRoot == null)
        {
            EditorGUILayout.HelpBox("まず、Prefab Modeでプレハブを開いてください。", MessageType.Info);
            return;
        }

        // Prefab 情報とスキャンボタン
        EditorGUILayout.LabelField("Prefab", scanRoot.name);

        if (GUILayout.Button("Scan Current Prefab", GUILayout.Height(30)))
        {
            ScanCurPrefab(scanRoot);
        }

        if (!isScanned)
        {
            return;
        }

        // チェック結果の集計
        EditorGUILayout.LabelField($"ノード数: {nodeCount}    検出件数: {issues.Count}");

        EditorGUILayout.HelpBox(
            "静的チェックの結果は調査の目安です。階層やコンポーネントを変更した場合は再スキャンしてください。Review は優先確認対象を示し、ボトルネックの確定を意味するものではありません。",
            MessageType.Info
        );

        // 重要度フィルター
        filter = EditorGUILayout.Popup("重要度フィルター", filter, new[] { "All", "Review", "Warning", "Info" });

        // リッチテキスト対応のボタンスタイル
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(EditorStyles.miniButton)
            {
                richText = true
            };
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);

        foreach (var issue in issues)
        {
            // 重要度によるフィルタリング
            if (issue.Target == null ||
                (filter != 0 && (int)issue.Level != 3 - filter))
            {
                continue;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // 重要度に応じたラベル色の取得
            string color = GetSeverityColor(issue.Level);

            string label =
                $"<color={color}>[{issue.Level}]</color> " +
                $"{issue.Target.name} — {issue.Rule}";

            // ボタンクリックで対象ノードを選択・ハイライト
            if (GUILayout.Button(label, buttonStyle))
            {
                Selection.activeGameObject = issue.Target;
                EditorGUIUtility.PingObject(issue.Target);
            }

            // ノードパスと問題の説明を表示
            EditorGUILayout.LabelField(
                issue.Path,
                EditorStyles.miniLabel
            );

            EditorGUILayout.LabelField(
                issue.Message,
                EditorStyles.wordWrappedLabel
            );

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndScrollView();

        if (issues.Count == 0)
        {
            EditorGUILayout.HelpBox(
                "現在のルールに該当する問題は検出されませんでした。",
                MessageType.Info
            );
        }
    }

    private string GetSeverityColor(Severity severity)
    {
        switch (severity)
        {
            case Severity.Info:
                return "#FFFFFF";

            case Severity.Warning:
                return "#FFFF00";

            case Severity.Review:
                return "#FF6666";

            default:
                return "#FFFFFF";
        }
    }

    private void ScanCurPrefab(GameObject root)
    {
        issues.Clear();
        scannedRoot = root;
        isScanned = true;

        var nodes = root.GetComponentsInChildren<Transform>(true);
        nodeCount = nodes.Length;

        foreach (var node in nodes)
        {
            var nodeGo = node.gameObject;

            // Canvas 関連のチェック
            if (nodeGo.TryGetComponent<Canvas>(out var canvas))
            {
                CheckCanvas(canvas, root.transform);
            }

            // 以降のルールは UI ノード（RectTransform）のみ対象
            if (!(node is RectTransform))
            {
                continue;
            }

            CheckRaycast(nodeGo);
            CheckLayout(nodeGo);
            CheckRendering(nodeGo);
            CheckText(nodeGo);
            CheckHierarchyDepth(node, root.transform);
        }

        issues.Sort((a, b) => b.Level.CompareTo(a.Level));
    }

    private void CheckHierarchyDepth(Transform node, Transform root)
    {
        int depth = 0;

        for (var point = node; point != null && point != root; point = point.parent)
        {
            depth++;
        }

        if (depth >= DepthThreshold)
        {
            Add(
                node.gameObject,
                Severity.Info,
                "Deep Hierarchy",
                $"現在の階層深度は {depth} で、閾値（{DepthThreshold}）以上です。不要なコンテナノードがないか確認してください。"
            );
        }
    }

    private void CheckCanvas(Canvas canvas, Transform root)
    {
        if (canvas.TryGetComponent<GraphicRaycaster>(out _) && !HasRaycastGraphic(canvas))
        {
            Add(
                canvas.gameObject,
                Severity.Info,
                "Graphic Raycaster",
                "この Canvas 配下に Raycast Target が見つかりません。GraphicRaycaster が必要か確認してください。"
            );
        }
    }

    private static bool HasRaycastGraphic(Canvas canvas)
    {
        foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
        {
            if (g.raycastTarget && g.GetComponentInParent<Canvas>(true) == canvas)
            {
                return true;
            }
        }
            
        return false;
    }

    private void CheckRaycast(GameObject go)
    {
        foreach (var graphic in go.GetComponents<Graphic>())
        {
            if (!graphic.raycastTarget || !graphic.enabled)
            {
                continue;
            }

            // 対象ノード自身がイベント処理コンポーネントを持つ場合は除外
            if (HasEventHandler(go))
            {
                continue;
            }

            bool hasParentHandler = false;
            bool hasParentRaycast = false;

            // 現在の Prefab 内の親階層のみをチェック
            if (go != scannedRoot)
            {
                for (var p = go.transform.parent; p != null; p = p.parent)
                {
                    if (HasRaycastTarget(p.gameObject))
                    {
                        hasParentRaycast = true;
                    }

                    if (HasEventHandler(p.gameObject))
                    {
                        hasParentHandler = true;
                        break;
                    }

                    if (p == scannedRoot.transform)
                    {
                        break;
                    }
                }
            }

            // ケース1：親階層にイベント処理コンポーネントが存在しない
            if (!hasParentHandler)
            {
                Add(
                    go,
                    Severity.Warning,
                    "Unnecessary Raycast Target",
                    "イベント処理コンポーネントが見つかりません。Raycast Target を有効にする必要があるか確認してください。"
                );
            }
            // ケース2：親階層にすでに Raycast Target が存在する
            else if (hasParentRaycast)
            {
                Add(
                    go,
                    Severity.Warning,
                    "Redundant Raycast Target",
                    "親階層にすでに Raycast Target が存在します。このノードでも重複してレイキャスト対象にする必要があるか確認してください。"
                );
            }
        }
    }

    private bool HasRaycastTarget(GameObject go)
    {
        foreach (var graphic in go.GetComponents<Graphic>())
        {
            if (graphic.enabled && graphic.raycastTarget)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasEventHandler(GameObject go)
    {
        foreach (var behaviour in go.GetComponents<MonoBehaviour>())
        {
            if (behaviour != null && behaviour.enabled && behaviour is IEventSystemHandler)
            {
                return true;
            }
        }

        return false;
    }

    private void CheckLayout(GameObject go)
    {
        var layout = go.GetComponent<LayoutGroup>();
        var fitter = go.GetComponent<ContentSizeFitter>();

        if (layout != null)
        {
            int count = 1;
            for (var p = go.transform.parent; p != null && p.IsChildOf(scannedRoot.transform); p = p.parent)
            {
                if (p.GetComponent<LayoutGroup>() != null)
                {
                    count++;
                }
            }
                
            if (count >= 2)
            {
                Add(go, count >= 3 ? Severity.Review : Severity.Warning, "Nested Layout Group", $"親階層を含め {count} 層の Layout Group がネストされています。動的レイアウト再構築のコストを確認してください。");
            }
        }

        if (layout != null && fitter != null)
        {
            Add(go, Severity.Warning, "Layout + Content Size Fitter", "組み合わせ自体は問題ありませんが、内容が頻繁に変化する場合はレイアウト再構築コストを確認してください。");
        }
            
        if (fitter != null && go != scannedRoot && go.transform.parent != null && go.transform.parent.GetComponent<LayoutGroup>() != null)
        {
            Add(go, Severity.Review, "Parent Layout + Fitter", "親の Layout Group と子の Content Size Fitter が同時にサイズを制御している可能性があります。制御軸やレイアウト競合を確認してください。");
        }
    }

    private void CheckRendering(GameObject go)
    {
        if (go.GetComponent<Mask>() != null)
        {
            Add(go, Severity.Warning, "Stencil Mask", "矩形クリッピングで要件を満たす場合、Mask の代わりに RectMask2D を使用できないか検討してください。");
        }
            
        if (go.GetComponent<Shadow>() != null)
        {
            Add(go, Severity.Info, "Shadow / Outline", "従来の UGUI Shadow / Outline は頂点数を増加させます。使用範囲を確認してください。");
        }
            
        var image = go.GetComponent<Image>();
        if (image != null && image.useSpriteMesh && image.type == Image.Type.Simple)
        {
            Add(go, Severity.Info, "Sprite Mesh", "Sprite Mesh が有効です。メッシュの複雑さと透明ピクセルの描画削減のトレードオフを確認してください。");
        }
    }

    private void CheckText(GameObject go)
    {
        var text = go.GetComponent<Text>();
        if (text != null && text.resizeTextForBestFit)
        {
            Add(go, Severity.Warning, "Text Best Fit", "動的テキストの場合、追加の文字サイズ計算コストが発生する可能性があります。");
        }
            
        // SerializedObject avoids a hard compile-time dependency on TextMeshPro.
        foreach (var component in go.GetComponents<MonoBehaviour>())
        {
            if (component == null)
            {
                continue;
            }

            var type = component.GetType();
            while (type != null && type.FullName != "TMPro.TMP_Text")
            {
                type = type.BaseType;
            }

            if (type == null)
            {
                continue;
            }

            var property = new SerializedObject(component).FindProperty("m_enableAutoSizing");
            if (property != null && property.propertyType == SerializedPropertyType.Boolean && property.boolValue)
            {
                Add(go, Severity.Warning, "TMP Auto Size", "動的テキストで Auto Size を有効にしている場合、レイアウト計算やメッシュ再構築のコストを確認してください。");
            }
        }
    }

    private void Add(GameObject go, Severity level, string rule, string message)
    {
        var path = go.name;
        for (var trans = go.transform; trans != scannedRoot.transform && trans.parent != null; trans = trans.parent)
        {
            path = trans.parent.name + "/" + path;
        }
            
        issues.Add(new Issue { Target = go, Level = level, Rule = rule, Message = message, Path = path });
    }
}
