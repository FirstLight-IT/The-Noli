using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class LibrarianGlobalAnalyticsRedesignInstaller
{
    private const string ScenePath = "Assets/Scenes/LibrarianDashboard.unity";

    private static readonly Color Charcoal = new(0.12f, 0.12f, 0.12f, 1f);
    private static readonly Color HeaderBlack = new(0.015f, 0.015f, 0.015f, 1f);
    private static readonly Color Ink = new(0.045f, 0.045f, 0.045f, 1f);
    private static readonly Color Coral = new(0.953f, 0.420f, 0.404f, 1f);
    private static readonly Color Paper = new(0.985f, 0.985f, 0.985f, 1f);
    private static readonly Color Rule = new(0.78f, 0.78f, 0.78f, 1f);

    [MenuItem("The Noli/Apply Librarian Analytics Reference Redesign")]
    public static void ApplyRedesign()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();

        GameObject dashboard = Find(roots, "Librarian Dashboard");
        LibrarianDashboardController controller =
            dashboard.GetComponent<LibrarianDashboardController>();
        GameObject analyticsRoot = Find(roots, "Global Analytics Redesign");

        StyleSharedChrome(roots);
        StyleAnalytics(analyticsRoot);
        InstallRefreshControls(controller, analyticsRoot);
        SetSafeTextOverflow(roots);
        MatchTeacherVerification(roots);

        Camera camera = roots.SelectMany(root =>
                root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault();
        if (camera != null)
            camera.backgroundColor = Charcoal;

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Applied the librarian Global Analytics reference redesign.");
    }

    [MenuItem("The Noli/Match Global Analytics to Teacher Verification")]
    public static void MatchTeacherVerification()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        MatchTeacherVerification(scene.GetRootGameObjects());
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void MatchTeacherVerification(GameObject[] roots)
    {
        GameObject verification = Find(roots, "Teacher Verification Redesign");
        GameObject analytics = Find(roots, "Global Analytics Redesign");
        GameObject content = Find(analytics, "Dashboard Content");
        GameObject referenceContent = Find(verification, "Teacher Verification Content");
        CopyRect(analytics, verification);
        CopyRect(content, referenceContent);

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        VerticalLayoutGroup referenceLayout = referenceContent.GetComponent<VerticalLayoutGroup>();
        RectOffset padding = referenceLayout.padding;
        layout.padding = new RectOffset(padding.left, padding.right, padding.top, padding.bottom);
        layout.spacing = referenceLayout.spacing;
        layout.childAlignment = referenceLayout.childAlignment;

        TMP_Text title = FindComponent<TMP_Text>(verification, "Teacher Verification Title");
        TMP_Text section = FindComponent<TMP_Text>(verification, "Account Creation Requests Title");
        TMP_Text tab = Find(verification, "Pending Requests Tab").GetComponentInChildren<TMP_Text>(true);
        TMP_Text card = Find(verification, "Pending Requests Summary").GetComponentInChildren<TMP_Text>(true);
        TMP_Text empty = FindComponent<TMP_Text>(verification, "Empty Requests Message");
        GameObject table = Find(analytics, "Artifact Discovery Table");
        GameObject referenceTable = Find(verification, "Teacher Account Applications");

        foreach (TMP_Text text in analytics.GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = title.font;
            text.fontSharedMaterial = title.fontSharedMaterial;
            text.text = text.text.Replace('—', '-');
        }

        TMP_Text analyticsTitle = FindComponent<TMP_Text>(analytics, "Global Analytics Title");
        TMP_Text analyticsSection = FindComponent<TMP_Text>(analytics, "Global Results Header Text");
        MatchTypography(analyticsTitle, title);
        MatchTypography(analyticsSection, section);
        CopyHeight(analyticsTitle.gameObject, title.gameObject);
        CopyHeight(analyticsSection.gameObject, section.gameObject);
        CopyHeight(Find(content, "1 Chapter Tabs"), Find(verification, "Teacher Request Tabs Row"));
        GameObject summary = Find(verification, "Teacher Verification Summary Row");
        CopyHeight(Find(content, "2 Participant Tabs"), summary);
        CopyHeight(Find(content, "3 Percentage Tabs"), summary);
        CopyHeight(table, referenceTable);

        foreach (string name in new[] { "Chapter 1 Tab", "Chapter 2 Tab", "Chapter 3 Tab" })
            MatchTypography(Find(analytics, name).GetComponentInChildren<TMP_Text>(true), tab);

        foreach (string name in new[]
                 {
                     "Unique Participants Card", "Average Playtime Card", "Player Engagement Card",
                     "Average Quiz Score Card", "Dialogue Skip Rate Card"
                 })
        {
            TMP_Text label = Find(analytics, name).GetComponentInChildren<TMP_Text>(true);
            MatchTypography(label, card);
            label.margin = card.margin;
        }

        TMP_Text message = FindComponent<TMP_Text>(analytics, "Global Analytics Message");
        MatchTypography(message, empty);
        message.textWrappingMode = TextWrappingModes.Normal;

        MatchTableLabel(table, "Table Title", FindComponent<TMP_Text>(referenceTable, "Table Title"));
        MatchTableLabel(table, "Artifact Discovery Average Text", tab);
        TMP_Text column = FindComponent<TMP_Text>(referenceTable, "TEACHER NAME Header");
        MatchTableLabel(table, "Artifact Column Header", column);
        MatchTableLabel(table, "Discovery Rate Column Header", column);
        MatchHeaderControls(analytics, padding, tab, empty);
    }

    private static void MatchTableLabel(GameObject table, string name, TMP_Text reference)
    {
        TMP_Text label = FindComponent<TMP_Text>(table, name);
        MatchTypography(label, reference);
        Vector2 size = label.rectTransform.sizeDelta;
        size.y = 0f;
        label.rectTransform.sizeDelta = size;
    }

    private static void MatchHeaderControls(
        GameObject analytics, RectOffset padding, TMP_Text tab, TMP_Text empty)
    {
        const float refreshWidth = 150f;
        const float refreshHeight = 40f;
        float headerTop = -padding.top;
        float headerBottom = headerTop - 50f;
        float refreshBottom = headerBottom + (50f - refreshHeight) * 0.5f;
        GameObject refresh = Find(analytics, "Refresh Global Analytics Button");
        RectTransform refreshRect = refresh.GetComponent<RectTransform>();
        SetRect(refreshRect, Vector2.one, Vector2.one);
        refreshRect.offsetMin = new Vector2(-padding.right - refreshWidth, refreshBottom);
        refreshRect.offsetMax = new Vector2(-padding.right, refreshBottom + refreshHeight);
        TMP_Text refreshLabel = refresh.GetComponentInChildren<TMP_Text>(true);
        MatchTypography(refreshLabel, tab);
        refreshLabel.textWrappingMode = TextWrappingModes.NoWrap;

        TMP_Text updated = FindComponent<TMP_Text>(analytics, "Last Updated Text");
        RectTransform updatedRect = updated.rectTransform;
        SetRect(updatedRect, new Vector2(0.5f, 1f), Vector2.one);
        updatedRect.offsetMin = new Vector2(0f, headerBottom);
        updatedRect.offsetMax = new Vector2(-padding.right - refreshWidth - 10f, headerTop);
        MatchTypography(updated, empty);
        updated.alignment = TextAlignmentOptions.MidlineRight;
        updated.enableAutoSizing = true;
        updated.fontSizeMin = 12f;
        updated.fontSizeMax = empty.fontSize;
        updated.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private static void MatchTypography(TMP_Text label, TMP_Text reference)
    {
        label.fontSize = reference.fontSize;
        label.fontStyle = reference.fontStyle;
        label.alignment = reference.alignment;
        label.enableAutoSizing = reference.enableAutoSizing;
    }

    private static void CopyRect(GameObject target, GameObject reference)
    {
        RectTransform destination = target.GetComponent<RectTransform>();
        RectTransform source = reference.GetComponent<RectTransform>();
        destination.anchorMin = source.anchorMin;
        destination.anchorMax = source.anchorMax;
        destination.pivot = source.pivot;
        destination.anchoredPosition = source.anchoredPosition;
        destination.sizeDelta = source.sizeDelta;
        destination.localScale = source.localScale;
        destination.localRotation = source.localRotation;
    }

    private static void CopyHeight(GameObject target, GameObject reference)
    {
        LayoutElement destination = target.GetComponent<LayoutElement>() ??
                                    target.AddComponent<LayoutElement>();
        LayoutElement source = reference.GetComponent<LayoutElement>();
        destination.minHeight = source.minHeight;
        destination.preferredHeight = source.preferredHeight;
        destination.flexibleHeight = source.flexibleHeight;
    }

    private static void SetSafeTextOverflow(GameObject[] roots)
    {
        foreach (GameObject root in roots)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                text.overflowMode = TextOverflowModes.Truncate;
        }
    }

    private static void StyleSharedChrome(GameObject[] roots)
    {
        SetImage(Find(roots, "Header"), HeaderBlack);
        SetImage(Find(roots, "Sidebar"), Charcoal);

        TMP_Text title = FindComponent<TMP_Text>(roots, "Dashboard Title");
        StyleText(title, Color.white, 36f, FontStyles.Normal);
        title.SetText("LIBRARIAN DASHBOARD");

        GameObject backButton = Find(roots, "Back Button");
        StylePanel(backButton, Paper, outlined: true);
        TMP_Text backLabel = backButton.GetComponentInChildren<TMP_Text>(true);
        StyleText(backLabel, Ink, 21f, FontStyles.Bold);
        backLabel.SetText("< BACK");

        GameObject teacherTab = Find(roots, "Teacher Verification Tab Button");
        StylePanel(teacherTab, Paper, outlined: true);
        StyleText(teacherTab.GetComponentInChildren<TMP_Text>(true), Ink, 20f,
            FontStyles.Bold);

        GameObject analyticsTab = Find(roots, "Global Analytics Tab Button");
        StylePanel(analyticsTab, Coral, outlined: true);
        StyleText(analyticsTab.GetComponentInChildren<TMP_Text>(true), Ink, 20f,
            FontStyles.Bold);
    }

    private static void StyleAnalytics(GameObject analyticsRoot)
    {
        SetImage(analyticsRoot, Paper);
        foreach (Image image in analyticsRoot.GetComponentsInChildren<Image>(true))
        {
            if (image.gameObject.name == "Rule")
                image.color = Rule;
        }

        foreach (TMP_Text text in analyticsRoot.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = Ink;
            text.overflowMode = TextOverflowModes.Truncate;
        }

        TMP_Text title = FindComponent<TMP_Text>(analyticsRoot, "Global Analytics Title");
        StyleText(title, Ink, 30f, FontStyles.Bold);

        TMP_Text resultsHeader = FindComponent<TMP_Text>(
            analyticsRoot, "Global Results Header Text");
        StyleText(resultsHeader, Ink, 27f, FontStyles.Bold);

        string[] cardNames =
        {
            "Unique Participants Card",
            "Average Playtime Card",
            "Player Engagement Card",
            "Average Quiz Score Card",
            "Dialogue Skip Rate Card",
            "Artifact Discovery Table"
        };
        foreach (string cardName in cardNames)
            StylePanel(Find(analyticsRoot, cardName), Paper, outlined: true);

        string[] tabNames = { "Chapter 1 Tab", "Chapter 2 Tab", "Chapter 3 Tab" };
        for (int index = 0; index < tabNames.Length; index++)
        {
            GameObject tab = Find(analyticsRoot, tabNames[index]);
            StylePanel(tab, index == 0 ? Coral : Paper, outlined: true);
            StyleText(tab.GetComponentInChildren<TMP_Text>(true), Ink, 20f,
                FontStyles.Bold);
        }

        TMP_Text tableTitle = FindComponent<TMP_Text>(analyticsRoot, "Table Title");
        if (tableTitle != null && tableTitle.text.Contains("DISCOVERY"))
            StyleText(tableTitle, Ink, 21f, FontStyles.Bold);

        TMP_Text chapterAverage = FindComponent<TMP_Text>(
            analyticsRoot, "Artifact Discovery Average Text");
        StyleText(chapterAverage, Ink, 17f, FontStyles.Bold);
    }

    private static void InstallRefreshControls(
        LibrarianDashboardController controller,
        GameObject analyticsRoot)
    {
        TMP_Text sourceText = FindComponent<TMP_Text>(analyticsRoot, "Global Analytics Title");

        GameObject updatedObject = FindOptional(analyticsRoot, "Last Updated Text") ??
                                   CreateUiObject("Last Updated Text", analyticsRoot.transform);
        RectTransform updatedRect = updatedObject.GetComponent<RectTransform>();
        SetRect(updatedRect, new Vector2(0.60f, 0.905f), new Vector2(0.82f, 0.975f));
        TMP_Text updatedText = GetOrAddText(updatedObject, sourceText);
        updatedText.SetText("LAST UPDATED: -");
        updatedText.alignment = TextAlignmentOptions.MidlineRight;
        updatedText.enableAutoSizing = true;
        updatedText.fontSizeMin = 12f;
        updatedText.fontSizeMax = 18f;
        updatedText.margin = new Vector4(4f, 0f, 10f, 0f);
        StyleText(updatedText, Ink, 18f, FontStyles.Bold);

        GameObject refreshObject = FindOptional(analyticsRoot, "Refresh Global Analytics Button") ??
                                   CreateUiObject(
                                       "Refresh Global Analytics Button",
                                       analyticsRoot.transform);
        RectTransform refreshRect = refreshObject.GetComponent<RectTransform>();
        SetRect(refreshRect, new Vector2(0.83f, 0.90f), new Vector2(0.97f, 0.975f));
        Image refreshImage = refreshObject.GetComponent<Image>() ??
                             refreshObject.AddComponent<Image>();
        refreshImage.color = Paper;
        Button refreshButton = refreshObject.GetComponent<Button>() ??
                               refreshObject.AddComponent<Button>();
        refreshButton.targetGraphic = refreshImage;
        AddOutline(refreshObject);

        GameObject labelObject = FindOptional(refreshObject, "Label") ??
                                 CreateUiObject("Label", refreshObject.transform);
        SetRect(labelObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        TMP_Text refreshLabel = GetOrAddText(labelObject, sourceText);
        refreshLabel.SetText("REFRESH");
        refreshLabel.alignment = TextAlignmentOptions.Center;
        refreshLabel.enableAutoSizing = true;
        refreshLabel.fontSizeMin = 13f;
        refreshLabel.fontSizeMax = 20f;
        StyleText(refreshLabel, Ink, 20f, FontStyles.Bold);

        SerializedObject serializedController = new(controller);
        serializedController.FindProperty("refreshGlobalAnalyticsButton")
            .objectReferenceValue = refreshButton;
        serializedController.FindProperty("lastUpdatedText")
            .objectReferenceValue = updatedText;
        serializedController.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject result = new(name, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        return result;
    }

    private static TMP_Text GetOrAddText(GameObject target, TMP_Text source)
    {
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>() ??
                              target.AddComponent<TextMeshProUGUI>();
        if (source != null)
            text.font = source.font;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static void StylePanel(GameObject target, Color color, bool outlined)
    {
        SetImage(target, color);
        NormalizeButtonColors(target);
        if (outlined)
            AddOutline(target);
    }

    private static void NormalizeButtonColors(GameObject target)
    {
        Button button = target.GetComponent<Button>();
        if (button == null)
            return;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.7f);
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    private static void SetImage(GameObject target, Color color)
    {
        Image image = target.GetComponent<Image>();
        if (image != null)
            image.color = color;
    }

    private static void AddOutline(GameObject target)
    {
        Outline outline = target.GetComponent<Outline>() ?? target.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = true;
    }

    private static void StyleText(
        TMP_Text text,
        Color color,
        float size,
        FontStyles style)
    {
        if (text == null)
            return;

        text.color = color;
        text.fontSize = size;
        text.fontStyle = style;
        text.overflowMode = TextOverflowModes.Truncate;
    }

    private static T FindComponent<T>(GameObject[] roots, string name) where T : Component
    {
        return Find(roots, name).GetComponent<T>();
    }

    private static T FindComponent<T>(GameObject root, string name) where T : Component
    {
        GameObject target = FindOptional(root, name);
        return target == null ? null : target.GetComponent<T>();
    }

    private static GameObject Find(GameObject[] roots, string name)
    {
        GameObject result = roots.Select(root => FindOptional(root, name))
            .FirstOrDefault(candidate => candidate != null);
        if (result == null)
            throw new InvalidOperationException($"Could not find '{name}' in {ScenePath}.");
        return result;
    }

    private static GameObject Find(GameObject root, string name)
    {
        GameObject result = FindOptional(root, name);
        if (result == null)
            throw new InvalidOperationException($"Could not find '{name}' below '{root.name}'.");
        return result;
    }

    private static GameObject FindOptional(GameObject root, string name)
    {
        if (root.name == name)
            return root;

        return root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == name)
            ?.gameObject;
    }
}
