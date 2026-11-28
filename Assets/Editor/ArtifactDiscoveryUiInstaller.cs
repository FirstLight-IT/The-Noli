using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ArtifactDiscoveryUiInstaller
{
    private const string LibrarianScenePath = "Assets/Scenes/LibrarianDashboard.unity";
    private const string TeacherScenePath = "Assets/Scenes/TeacherClassroomDashboard.unity";
    private const string PrefabFolder = "Assets/Prefabs/UI";
    private const string RowPrefabPath = PrefabFolder + "/ArtifactDiscoveryRow.prefab";

    private static readonly Color Ink = new(0.045f, 0.045f, 0.045f, 1f);
    private static readonly Color Paper = new(0.985f, 0.985f, 0.985f, 1f);
    private static readonly Color RowPaper = new(0.955f, 0.955f, 0.955f, 1f);
    private static readonly Color Coral = new(0.953f, 0.420f, 0.404f, 1f);

    [MenuItem("The Noli/Install Editable Artifact Discovery UI")]
    public static void Install()
    {
        EnsureFolder("Assets/Prefabs", "UI");
        GameObject rowPrefab = CreateRowPrefabIfMissing();
        if (rowPrefab == null || !EditorUtility.IsPersistent(rowPrefab))
            throw new InvalidOperationException("Artifact discovery row prefab did not load as a persistent asset.");
        InstallLibrarianScene(rowPrefab);
        InstallTeacherScene(rowPrefab);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Installed editable artifact discovery UI in the librarian and teacher dashboards.");
    }

    private static GameObject CreateRowPrefabIfMissing()
    {
        GameObject existingAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
        if (existingAsset != null)
            return existingAsset;

        GameObject root = new("Artifact Discovery Row", typeof(RectTransform));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(0f, 27f);

        Image background = root.AddComponent<Image>();
        background.color = RowPaper;
        background.raycastTarget = false;

        LayoutElement layout = root.AddComponent<LayoutElement>();
        layout.minHeight = 27f;
        layout.preferredHeight = 27f;
        layout.flexibleHeight = 0f;

        GameObject nameObject = CreateUiObject("Artifact Name", root.transform);
        SetRect(nameObject.GetComponent<RectTransform>(),
            new Vector2(0.03f, 0f), new Vector2(0.74f, 1f));
        TextMeshProUGUI nameText = nameObject.AddComponent<TextMeshProUGUI>();
        ConfigureRowText(nameText, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        nameText.SetText("Artifact name");

        GameObject rateObject = CreateUiObject("Discovery Rate", root.transform);
        SetRect(rateObject.GetComponent<RectTransform>(),
            new Vector2(0.74f, 0f), new Vector2(0.97f, 1f));
        TextMeshProUGUI rateText = rateObject.AddComponent<TextMeshProUGUI>();
        ConfigureRowText(rateText, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        rateText.SetText("0%");

        ArtifactDiscoveryRowView view = root.AddComponent<ArtifactDiscoveryRowView>();
        SerializedObject serializedView = new(view);
        serializedView.FindProperty("artifactNameText").objectReferenceValue = nameText;
        serializedView.FindProperty("discoveryRateText").objectReferenceValue = rateText;
        serializedView.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, RowPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(RowPrefabPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
    }

    private static void InstallLibrarianScene(GameObject rowPrefab)
    {
        Scene scene = EditorSceneManager.OpenScene(LibrarianScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        LibrarianDashboardController controller = roots
            .SelectMany(root => root.GetComponentsInChildren<LibrarianDashboardController>(true))
            .FirstOrDefault();
        if (controller == null)
            throw new InvalidOperationException("Librarian dashboard controller was not found.");

        GameObject table = Find(roots, "Artifact Discovery Table", LibrarianScenePath);
        foreach (TMP_Text text in table.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.gameObject.name.StartsWith("Artifact ", StringComparison.Ordinal) &&
                (text.gameObject.name.EndsWith(" Label", StringComparison.Ordinal) ||
                 text.gameObject.name.EndsWith(" Rate", StringComparison.Ordinal)))
                text.gameObject.SetActive(false);
        }

        GameObject scrollObject = FindOptional(table, "Artifact Discovery Scroll View") ??
                                  CreateUiObject("Artifact Discovery Scroll View", table.transform);
        SetRect(scrollObject.GetComponent<RectTransform>(),
            new Vector2(0.04f, 0.055f), new Vector2(0.96f, 0.735f));
        Image scrollBackground = GetOrAdd<Image>(scrollObject);
        scrollBackground.color = Paper;

        GameObject viewportObject = FindOptional(scrollObject, "Viewport") ??
                                    CreateUiObject("Viewport", scrollObject.transform);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        SetRect(viewport, Vector2.zero, Vector2.one);
        GetOrAdd<RectMask2D>(viewportObject);

        GameObject contentObject = FindOptional(viewportObject, "Content") ??
                                   CreateUiObject("Content", viewportObject.transform);
        RectTransform content = contentObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        ConfigureCompactLayout(contentObject);
        ScrollRect scroll = GetOrAdd<ScrollRect>(scrollObject);
        ConfigureScroll(scroll, viewport, content);

        SerializedObject serializedController = new(controller);
        serializedController.FindProperty("artifactDiscoveryScroll").objectReferenceValue = scroll;
        serializedController.FindProperty("artifactDiscoveryContent").objectReferenceValue = content;
        SerializedProperty rowPrefabProperty =
            serializedController.FindProperty("artifactDiscoveryRowPrefab");
        rowPrefabProperty.objectReferenceValue = rowPrefab;
        serializedController.ApplyModifiedPropertiesWithoutUndo();
        serializedController.Update();
        if (rowPrefabProperty.objectReferenceValue == null)
            throw new InvalidOperationException("Librarian row prefab reference did not serialize.");

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void InstallTeacherScene(GameObject rowPrefab)
    {
        Scene scene = EditorSceneManager.OpenScene(TeacherScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        TeacherClassroomDashboardController controller = roots
            .SelectMany(root => root.GetComponentsInChildren<TeacherClassroomDashboardController>(true))
            .FirstOrDefault();
        if (controller == null)
            throw new InvalidOperationException("Teacher classroom dashboard controller was not found.");

        SerializedObject serializedController = new(controller);
        AnalyticsMetricBarView artifactMetric = serializedController
            .FindProperty("artifactMetric").objectReferenceValue as AnalyticsMetricBarView;
        if (artifactMetric == null)
            throw new InvalidOperationException("Teacher artifact metric was not assigned.");

        Button detailsButton = GetOrAdd<Button>(artifactMetric.gameObject);
        detailsButton.targetGraphic = artifactMetric.GetComponent<Graphic>();

        Canvas canvas = roots.SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
            .FirstOrDefault();
        if (canvas == null)
            throw new InvalidOperationException("Teacher dashboard Canvas was not found.");

        TMP_Text fontSource = canvas.GetComponentInChildren<TMP_Text>(true);
        GameObject overlayObject = FindOptional(canvas.gameObject,
            "Artifact Discovery Details Overlay") ??
            CreateUiObject("Artifact Discovery Details Overlay", canvas.transform);
        SetRect(overlayObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        Image backdrop = GetOrAdd<Image>(overlayObject);
        backdrop.color = new Color(0f, 0f, 0f, 0.72f);

        GameObject panel = FindOptional(overlayObject, "Panel") ??
                           CreateUiObject("Panel", overlayObject.transform);
        SetRect(panel.GetComponent<RectTransform>(),
            new Vector2(0.19f, 0.08f), new Vector2(0.81f, 0.92f));
        GetOrAdd<Image>(panel).color = Paper;
        Outline outline = GetOrAdd<Outline>(panel);
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(3f, -3f);

        TMP_Text title = GetOrAddText(panel, "Title", fontSource);
        SetRect(title.rectTransform, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.96f));
        ConfigureOverlayText(title, 28f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
        title.SetText("ARTIFACT DISCOVERY");

        TMP_Text summary = GetOrAddText(panel, "Summary", fontSource);
        SetRect(summary.rectTransform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.87f));
        ConfigureOverlayText(summary, 17f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        summary.SetText("Individual artifact discovery rates");

        GameObject scrollObject = FindOptional(panel, "Artifact Discovery Scroll View") ??
                                  CreateUiObject("Artifact Discovery Scroll View", panel.transform);
        SetRect(scrollObject.GetComponent<RectTransform>(),
            new Vector2(0.05f, 0.13f), new Vector2(0.95f, 0.79f));
        GetOrAdd<Image>(scrollObject).color = Paper;

        GameObject viewportObject = FindOptional(scrollObject, "Viewport") ??
                                    CreateUiObject("Viewport", scrollObject.transform);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        SetRect(viewport, Vector2.zero, Vector2.one);
        GetOrAdd<RectMask2D>(viewportObject);

        GameObject contentObject = FindOptional(viewportObject, "Content") ??
                                   CreateUiObject("Content", viewportObject.transform);
        RectTransform content = contentObject.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        ConfigureCompactLayout(contentObject);

        ScrollRect scroll = GetOrAdd<ScrollRect>(scrollObject);
        ConfigureScroll(scroll, viewport, content);

        GameObject closeObject = FindOptional(panel, "Close") ??
                                 CreateUiObject("Close", panel.transform);
        SetRect(closeObject.GetComponent<RectTransform>(),
            new Vector2(0.72f, 0.025f), new Vector2(0.95f, 0.105f));
        Image closeImage = GetOrAdd<Image>(closeObject);
        closeImage.color = Coral;
        Button closeButton = GetOrAdd<Button>(closeObject);
        closeButton.targetGraphic = closeImage;
        TMP_Text closeLabel = GetOrAddText(closeObject, "Label", fontSource);
        SetRect(closeLabel.rectTransform, Vector2.zero, Vector2.one);
        ConfigureOverlayText(closeLabel, 19f, FontStyles.Bold, TextAlignmentOptions.Center);
        closeLabel.SetText("CLOSE");

        ArtifactDiscoveryDetailsOverlay overlay =
            GetOrAdd<ArtifactDiscoveryDetailsOverlay>(overlayObject);
        SerializedObject serializedOverlay = new(overlay);
        serializedOverlay.FindProperty("titleText").objectReferenceValue = title;
        serializedOverlay.FindProperty("summaryText").objectReferenceValue = summary;
        serializedOverlay.FindProperty("scrollRect").objectReferenceValue = scroll;
        serializedOverlay.FindProperty("contentRoot").objectReferenceValue = content;
        SerializedProperty rowPrefabProperty = serializedOverlay.FindProperty("rowPrefab");
        rowPrefabProperty.objectReferenceValue = rowPrefab;
        serializedOverlay.FindProperty("closeButton").objectReferenceValue = closeButton;
        serializedOverlay.ApplyModifiedPropertiesWithoutUndo();
        serializedOverlay.Update();
        if (rowPrefabProperty.objectReferenceValue == null)
            throw new InvalidOperationException("Teacher row prefab reference did not serialize.");

        serializedController.FindProperty("artifactDetailsButton").objectReferenceValue = detailsButton;
        serializedController.FindProperty("artifactDetailsOverlay").objectReferenceValue = overlay;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        overlayObject.SetActive(false);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(overlay);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureCompactLayout(GameObject contentObject)
    {
        VerticalLayoutGroup layout = GetOrAdd<VerticalLayoutGroup>(contentObject);
        layout.padding = new RectOffset(7, 7, 3, 3);
        layout.spacing = 1f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = GetOrAdd<ContentSizeFitter>(contentObject);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static void ConfigureScroll(
        ScrollRect scroll,
        RectTransform viewport,
        RectTransform content)
    {
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;
    }

    private static void ConfigureRowText(
        TextMeshProUGUI text,
        TextAlignmentOptions alignment,
        FontStyles style)
    {
        text.color = Ink;
        text.fontSize = 14f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = 14f;
        text.alignment = alignment;
        text.fontStyle = style;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
    }

    private static void ConfigureOverlayText(
        TMP_Text text,
        float size,
        FontStyles style,
        TextAlignmentOptions alignment)
    {
        text.color = Ink;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;
    }

    private static TMP_Text GetOrAddText(GameObject parent, string name, TMP_Text source)
    {
        GameObject target = FindOptional(parent, name) ?? CreateUiObject(name, parent.transform);
        TextMeshProUGUI text = GetOrAdd<TextMeshProUGUI>(target);
        if (source != null)
            text.font = source.font;
        return text;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        return target.GetComponent<T>() ?? target.AddComponent<T>();
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject result = new(name, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        return result;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static GameObject Find(
        GameObject[] roots,
        string name,
        string scenePath)
    {
        GameObject result = roots.Select(root => FindOptional(root, name))
            .FirstOrDefault(candidate => candidate != null);
        if (result == null)
            throw new InvalidOperationException($"Could not find '{name}' in {scenePath}.");
        return result;
    }

    private static GameObject FindOptional(GameObject root, string name)
    {
        if (root.name == name)
            return root;

        return root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(candidate => candidate.name == name)
            ?.gameObject;
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }
}
