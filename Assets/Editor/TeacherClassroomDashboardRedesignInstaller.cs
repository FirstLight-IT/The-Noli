using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TeacherClassroomDashboardRedesignInstaller
{
    private const string ScenePath = "Assets/Scenes/TeacherClassroomDashboard.unity";
    private const string DashboardFontPath = "Assets/Fonts/animeace2_reg SDF.asset";

    private static readonly Color Charcoal = new(0.12f, 0.12f, 0.12f, 1f);
    private static readonly Color HeaderBlack = new(0.015f, 0.015f, 0.015f, 1f);
    private static readonly Color Ink = new(0.045f, 0.045f, 0.045f, 1f);
    private static readonly Color Coral = new(0.953f, 0.420f, 0.404f, 1f);
    private static readonly Color Paper = new(0.985f, 0.985f, 0.985f, 1f);
    private static readonly Color SoftPaper = new(0.92f, 0.92f, 0.92f, 1f);
    private static readonly Color Rule = new(0.78f, 0.78f, 0.78f, 1f);

    [MenuItem("The Noli/Apply Teacher Classroom Dashboard Redesign")]
    public static void ApplyRedesign()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        TMP_FontAsset dashboardFont =
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DashboardFontPath);

        GameObject dashboardRoot = Find(roots, "Classroom Dashboard Root");
        GameObject title = Find(roots, "Classroom Dashboard Title");
        GameObject classroomSummary = Find(roots, "Classroom Dashboard Summary");
        GameObject studentSummary = Find(roots, "Classroom Dashboard Student Summary");
        GameObject content = Find(roots, "Classroom Dashboard Content");
        GameObject actions = Find(roots, "Classroom Dashboard Actions");

        dashboardRoot.GetComponentInParent<CanvasScaler>().screenMatchMode =
            CanvasScaler.ScreenMatchMode.Expand;
        ConfigureRoot(dashboardRoot);
        ConfigureHeader(dashboardRoot, title, actions);
        ConfigureInfoRow(dashboardRoot, classroomSummary, studentSummary);
        ConfigureContent(content);
        ConfigureRoster(roots);
        ConfigureAnalytics(roots);
        ConfigureOverlay(roots);
        StyleTypography(roots, dashboardFont);
        StyleButtons(roots);
        StyleCamera(roots);
        ValidateStructure(roots);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Applied the teacher classroom dashboard layout and palette redesign.");
    }

    private static void ConfigureRoot(GameObject root)
    {
        SetImage(root, Charcoal);
        VerticalLayoutGroup layout = GetOrAdd<VerticalLayoutGroup>(root);
        layout.padding = new RectOffset(30, 30, 30, 30);
        layout.spacing = 15f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    private static void ConfigureHeader(
        GameObject root,
        GameObject title,
        GameObject actions)
    {
        GameObject header = EnsureContainer(root.transform, "Dashboard Header");
        header.transform.SetSiblingIndex(0);
        title.transform.SetParent(header.transform, false);
        actions.transform.SetParent(header.transform, false);
        title.transform.SetSiblingIndex(0);
        actions.transform.SetSiblingIndex(1);

        SetImage(header, HeaderBlack);
        AddOutline(header);
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(header);
        layout.padding = new RectOffset(22, 18, 10, 10);
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        SetLayout(header, minHeight: 88f, preferredHeight: 92f, flexibleHeight: 0f);

        SetLayout(title, preferredWidth: 0f, flexibleWidth: 1f, flexibleHeight: 1f);
        TMP_Text titleText = title.GetComponent<TMP_Text>();
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.fontSize = 34f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;

        HorizontalLayoutGroup actionsLayout = GetOrAdd<HorizontalLayoutGroup>(actions);
        actionsLayout.padding = new RectOffset(0, 0, 0, 0);
        actionsLayout.spacing = 12f;
        actionsLayout.childAlignment = TextAnchor.MiddleRight;
        actionsLayout.childControlWidth = true;
        actionsLayout.childControlHeight = true;
        actionsLayout.childForceExpandWidth = true;
        actionsLayout.childForceExpandHeight = true;
        SetLayout(actions, minWidth: 460f, preferredWidth: 460f,
            flexibleWidth: 0f, flexibleHeight: 1f);

        GameObject refresh = Find(actions, "Classroom Dashboard Refresh Button");
        GameObject back = Find(actions, "Classroom Dashboard Back Button");
        SetImage(refresh, Coral);
        SetImage(back, Paper);
        AddOutline(refresh);
        AddOutline(back);
        SetLayout(refresh, minHeight: 52f, preferredWidth: 0f, preferredHeight: 58f,
            flexibleWidth: 1f);
        refresh.GetComponentInChildren<TMP_Text>(true).SetText("Refresh");
        SetLayout(back, minHeight: 52f, preferredWidth: 0f, preferredHeight: 58f,
            flexibleWidth: 1f);
        back.GetComponentInChildren<TMP_Text>(true).SetText("Classrooms");
    }

    private static void ConfigureInfoRow(
        GameObject root,
        GameObject classroomSummary,
        GameObject studentSummary)
    {
        GameObject row = EnsureContainer(root.transform, "Dashboard Info Row");
        row.transform.SetSiblingIndex(1);
        HorizontalLayoutGroup rowLayout = GetOrAdd<HorizontalLayoutGroup>(row);
        rowLayout.padding = new RectOffset(0, 0, 0, 0);
        rowLayout.spacing = 15f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = true;
        SetLayout(row, minHeight: 76f, preferredHeight: 82f, flexibleHeight: 0f);

        GameObject summaryCard = EnsureContainer(row.transform, "Dashboard Summary Card");
        GameObject studentCard = EnsureContainer(row.transform, "Dashboard Student Summary Card");
        classroomSummary.transform.SetParent(summaryCard.transform, false);
        studentSummary.transform.SetParent(studentCard.transform, false);
        summaryCard.transform.SetSiblingIndex(0);
        studentCard.transform.SetSiblingIndex(1);

        ConfigureTextCard(summaryCard, classroomSummary, "Join code: -\nStatus: -");
        ConfigureTextCard(studentCard, studentSummary, "Students: -\nAnalytics uploaded: -");
    }

    private static void ConfigureTextCard(
        GameObject card,
        GameObject text,
        string placeholder)
    {
        SetImage(card, Paper);
        AddOutline(card);
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(card);
        layout.padding = new RectOffset(14, 14, 5, 5);
        layout.spacing = 0f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        SetLayout(card, minWidth: 180f, preferredWidth: 0f, flexibleWidth: 1f,
            flexibleHeight: 1f);
        SetLayout(text, flexibleWidth: 1f, flexibleHeight: 1f);

        TMP_Text label = text.GetComponent<TMP_Text>();
        label.SetText(placeholder);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.fontSize = 17f;
        label.fontStyle = FontStyles.Bold;
    }

    private static void ConfigureContent(GameObject content)
    {
        content.transform.SetSiblingIndex(2);
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(content);
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 15f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        SetLayout(content, minHeight: 650f, preferredHeight: 720f,
            flexibleHeight: 1f);
    }

    private static void ConfigureRoster(GameObject[] roots)
    {
        GameObject panel = Find(roots, "Dashboard Student Roster Panel");
        SetImage(panel, Paper);
        AddOutline(panel);
        SetLayout(panel, minWidth: 390f, preferredWidth: 430f,
            flexibleWidth: 0f, flexibleHeight: 1f);
        VerticalLayoutGroup panelLayout = GetOrAdd<VerticalLayoutGroup>(panel);
        panelLayout.padding = new RectOffset(18, 18, 16, 16);
        panelLayout.spacing = 10f;
        panelLayout.childAlignment = TextAnchor.UpperLeft;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        panelLayout.childForceExpandWidth = true;
        panelLayout.childForceExpandHeight = false;

        GameObject title = Find(panel, "Dashboard Student Roster Title");
        SetLayout(title, minHeight: 42f, preferredHeight: 44f, flexibleHeight: 0f);
        TMP_Text titleText = title.GetComponent<TMP_Text>();
        titleText.SetText("STUDENT UPLOADS");
        titleText.fontSize = 23f;
        titleText.fontStyle = FontStyles.Bold;

        GameObject cards = Find(panel, "Dashboard Student Cards");
        SetLayout(cards, minHeight: 619f, preferredHeight: 631f,
            flexibleHeight: 1f);
        VerticalLayoutGroup cardsLayout = GetOrAdd<VerticalLayoutGroup>(cards);
        cardsLayout.padding = new RectOffset(0, 0, 0, 0);
        cardsLayout.spacing = 5f;
        cardsLayout.childAlignment = TextAnchor.UpperLeft;
        cardsLayout.childControlWidth = true;
        cardsLayout.childControlHeight = true;
        cardsLayout.childForceExpandWidth = true;
        cardsLayout.childForceExpandHeight = false;

        foreach (Transform child in cards.transform)
        {
            GameObject card = child.gameObject;
            SetImage(card, SoftPaper);
            AddOutline(card, distance: 1f);
            SetLayout(card, minHeight: 47f, preferredHeight: 48f,
                flexibleHeight: 0f);
            TMP_Text label = card.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.fontSize = 16f;
                label.enableAutoSizing = true;
                label.fontSizeMin = 14f;
                label.fontSizeMax = 16f;
                label.richText = false;
                label.margin = new Vector4(10f, 2f, 10f, 2f);
                label.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }

        GameObject controls = Find(panel, "Dashboard Student Page Controls");
        SetLayout(controls, minHeight: 46f, preferredHeight: 50f,
            flexibleHeight: 0f);
        HorizontalLayoutGroup controlsLayout = GetOrAdd<HorizontalLayoutGroup>(controls);
        controlsLayout.spacing = 8f;
        controlsLayout.childAlignment = TextAnchor.MiddleCenter;
        controlsLayout.childControlWidth = true;
        controlsLayout.childControlHeight = true;
        controlsLayout.childForceExpandWidth = false;
        controlsLayout.childForceExpandHeight = true;

        GameObject previous = Find(controls, "Dashboard Previous Students Button");
        GameObject next = Find(controls, "Dashboard Next Students Button");
        GameObject page = Find(controls, "Dashboard Student Page Text");
        SetImage(previous, Paper);
        SetImage(next, Coral);
        AddOutline(previous);
        AddOutline(next);
        SetLayout(previous, flexibleWidth: 1f, flexibleHeight: 1f);
        SetLayout(next, flexibleWidth: 1f, flexibleHeight: 1f);
        SetLayout(page, minWidth: 110f, preferredWidth: 125f,
            flexibleWidth: 0f, flexibleHeight: 1f);
    }

    private static void ConfigureAnalytics(GameObject[] roots)
    {
        GameObject panel = Find(roots, "Dashboard Classroom Analytics Panel");
        SetImage(panel, Paper);
        AddOutline(panel);
        SetLayout(panel, minWidth: 760f, preferredWidth: 1100f,
            flexibleWidth: 1f, flexibleHeight: 1f);
        VerticalLayoutGroup panelLayout = GetOrAdd<VerticalLayoutGroup>(panel);
        panelLayout.padding = new RectOffset(18, 18, 16, 16);
        panelLayout.spacing = 12f;
        panelLayout.childAlignment = TextAnchor.UpperLeft;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        panelLayout.childForceExpandWidth = true;
        panelLayout.childForceExpandHeight = false;

        GameObject overview = Find(panel, "Dashboard Analytics Overview");
        GameObject overviewCard = EnsureContainer(panel.transform,
            "Dashboard Analytics Overview Card");
        overview.transform.SetParent(overviewCard.transform, false);
        overviewCard.transform.SetSiblingIndex(0);
        SetImage(overviewCard, Paper);
        AddOutline(overviewCard);
        HorizontalLayoutGroup overviewLayout = GetOrAdd<HorizontalLayoutGroup>(overviewCard);
        overviewLayout.padding = new RectOffset(16, 16, 10, 10);
        overviewLayout.childAlignment = TextAnchor.MiddleLeft;
        overviewLayout.childControlWidth = true;
        overviewLayout.childControlHeight = true;
        overviewLayout.childForceExpandWidth = true;
        overviewLayout.childForceExpandHeight = true;
        SetLayout(overviewCard, minHeight: 142f, preferredHeight: 154f,
            flexibleHeight: 0f);
        SetLayout(overview, flexibleWidth: 1f, flexibleHeight: 1f);
        overview.GetComponent<TMP_Text>().fontSize = 20f;

        GameObject dropdown = Find(panel, "Dashboard Chapter Dropdown");
        dropdown.transform.SetSiblingIndex(1);
        SetImage(dropdown, Coral);
        TMP_Text itemText = dropdown.GetComponent<TMP_Dropdown>().itemText;
        itemText.fontSize = 18f;
        RectTransform item = (RectTransform)itemText.transform.parent;
        RectTransform options = (RectTransform)item.parent;
        item.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 34f);
        options.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 42f);
        AddOutline(dropdown);
        SetLayout(dropdown, minHeight: 52f, preferredHeight: 58f,
            flexibleHeight: 0f);

        GameObject rowOne = EnsureContainer(panel.transform, "Dashboard Metric Row 1");
        GameObject rowTwo = EnsureContainer(panel.transform, "Dashboard Metric Row 2");
        rowOne.transform.SetSiblingIndex(2);
        rowTwo.transform.SetSiblingIndex(3);
        ConfigureMetricRow(rowOne);
        ConfigureMetricRow(rowTwo);

        GameObject engagement = Find(panel, "Dashboard Engagement Metric");
        GameObject quiz = Find(panel, "Dashboard Quiz Metric");
        GameObject dialogue = Find(panel, "Dashboard Dialogue Metric");
        GameObject artifact = Find(panel, "Dashboard Artifact Metric");
        engagement.transform.SetParent(rowOne.transform, false);
        quiz.transform.SetParent(rowOne.transform, false);
        dialogue.transform.SetParent(rowTwo.transform, false);
        artifact.transform.SetParent(rowTwo.transform, false);
        engagement.transform.SetSiblingIndex(0);
        quiz.transform.SetSiblingIndex(1);
        dialogue.transform.SetSiblingIndex(0);
        artifact.transform.SetSiblingIndex(1);

        foreach (GameObject metric in new[] { engagement, quiz, dialogue, artifact })
            ConfigureMetric(metric);
    }

    private static void ConfigureMetricRow(GameObject row)
    {
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(row);
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        SetLayout(row, minHeight: 155f, preferredHeight: 185f,
            flexibleHeight: 1f);
    }

    private static void ConfigureMetric(GameObject metric)
    {
        SetImage(metric, Paper);
        AddOutline(metric);
        SetLayout(metric, minWidth: 260f, minHeight: 145f,
            preferredHeight: 175f, flexibleWidth: 1f, flexibleHeight: 1f);
        VerticalLayoutGroup layout = GetOrAdd<VerticalLayoutGroup>(metric);
        layout.padding = new RectOffset(14, 14, 12, 12);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        GameObject header = Find(metric, "Metric Header");
        SetLayout(header, minHeight: 28f, preferredHeight: 32f,
            flexibleHeight: 0f);
        HorizontalLayoutGroup headerLayout = header.GetComponent<HorizontalLayoutGroup>();
        headerLayout.childForceExpandWidth = false;
        headerLayout.spacing = 10f;
        SetLayout(Find(header, "Metric Label"), preferredHeight: 28f, flexibleWidth: 1f);
        SetLayout(Find(header, "Metric Percentage"), minWidth: 114f,
            preferredWidth: 114f, preferredHeight: 28f, flexibleWidth: 0f);
        GameObject bar = Find(metric, "Metric Bar");
        SetImage(bar, Rule);
        SetLayout(bar, minHeight: 16f, preferredHeight: 18f,
            flexibleHeight: 0f);
        GameObject fill = Find(bar, "Fill");
        SetImage(fill, Coral);
        GameObject secondary = Find(metric, "Metric Secondary");
        SetLayout(secondary, minHeight: 38f, preferredHeight: 42f,
            flexibleHeight: 0f);
    }

    private static void ConfigureOverlay(GameObject[] roots)
    {
        GameObject overlay = Find(roots, "Artifact Discovery Details Overlay");
        SetImage(overlay, new Color(0.015f, 0.015f, 0.015f, 0.78f));
        GameObject panel = Find(overlay, "Panel");
        SetImage(panel, Paper);
        AddOutline(panel);
        GameObject close = Find(panel, "Close");
        SetImage(close, Coral);
        AddOutline(close);
    }

    private static void StyleTypography(GameObject[] roots, TMP_FontAsset dashboardFont)
    {
        foreach (TMP_Text text in roots.SelectMany(root =>
                     root.GetComponentsInChildren<TMP_Text>(true)))
        {
            if (dashboardFont != null)
                text.font = dashboardFont;
            text.color = Ink;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            switch (text.gameObject.name)
            {
                case "Classroom Dashboard Title":
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.enableAutoSizing = true;
                    text.fontSizeMin = 26f;
                    text.fontSizeMax = 34f;
                    text.richText = false;
                    break;
                case "Classroom Dashboard Student Summary":
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.enableAutoSizing = true;
                    text.fontSizeMin = 14f;
                    text.fontSizeMax = 17f;
                    text.richText = false;
                    break;
                case "Classroom Dashboard Summary":
                    text.richText = false;
                    goto case "Dashboard Analytics Overview";
                case "Dashboard Analytics Overview":
                case "Metric Secondary":
                case "Summary":
                    text.textWrappingMode = TextWrappingModes.Normal;
                    break;
            }
        }

        TMP_Text title = Find(roots, "Classroom Dashboard Title").GetComponent<TMP_Text>();
        title.color = Color.white;
        title.fontSize = 34f;
        title.fontStyle = FontStyles.Bold;

        foreach (string buttonName in new[]
                 {
                     "Classroom Dashboard Refresh Button",
                     "Classroom Dashboard Back Button",
                     "Dashboard Previous Students Button",
                     "Dashboard Next Students Button"
                 })
        {
            TMP_Text label = Find(roots, buttonName).GetComponentInChildren<TMP_Text>(true);
            if (label == null)
                continue;
            label.color = Ink;
            label.margin = new Vector4(8f, 0f, 8f, 0f);
            label.fontSize = 17f;
            label.fontStyle = FontStyles.Bold;
        }
    }

    private static void StyleButtons(GameObject[] roots)
    {
        foreach (Button button in roots.SelectMany(root =>
                     root.GetComponentsInChildren<Button>(true)))
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.7f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }
    }

    private static void StyleCamera(GameObject[] roots)
    {
        Camera camera = roots.SelectMany(root =>
                root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault();
        if (camera != null)
            camera.backgroundColor = Charcoal;
    }

    private static void ValidateStructure(GameObject[] roots)
    {
        GameObject header = Find(roots, "Dashboard Header");
        GameObject infoRow = Find(roots, "Dashboard Info Row");
        GameObject firstMetricRow = Find(roots, "Dashboard Metric Row 1");
        GameObject secondMetricRow = Find(roots, "Dashboard Metric Row 2");
        if (header.GetComponent<HorizontalLayoutGroup>() == null ||
            infoRow.GetComponent<HorizontalLayoutGroup>() == null ||
            firstMetricRow.GetComponent<HorizontalLayoutGroup>() == null ||
            secondMetricRow.GetComponent<HorizontalLayoutGroup>() == null)
        {
            throw new InvalidOperationException(
                "The teacher dashboard redesign is missing a required layout row.");
        }

        if (firstMetricRow.transform.childCount != 2 ||
            secondMetricRow.transform.childCount != 2)
        {
            throw new InvalidOperationException(
                "The teacher dashboard metrics were not arranged into two pairs.");
        }
    }

    private static GameObject EnsureContainer(Transform parent, string name)
    {
        Transform existing = parent.Cast<Transform>()
            .FirstOrDefault(child => child.name == name);
        if (existing != null)
            return existing.gameObject;

        GameObject result = new(name, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        ResetRect(result.GetComponent<RectTransform>());
        return result;
    }

    private static void ResetRect(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    private static void SetLayout(
        GameObject target,
        float minWidth = -1f,
        float minHeight = -1f,
        float preferredWidth = -1f,
        float preferredHeight = -1f,
        float flexibleWidth = -1f,
        float flexibleHeight = -1f)
    {
        LayoutElement element = GetOrAdd<LayoutElement>(target);
        element.minWidth = minWidth;
        element.minHeight = minHeight;
        element.preferredWidth = preferredWidth;
        element.preferredHeight = preferredHeight;
        element.flexibleWidth = flexibleWidth;
        element.flexibleHeight = flexibleHeight;
    }

    private static void SetImage(GameObject target, Color color)
    {
        Image image = target.GetComponent<Image>() ?? target.AddComponent<Image>();
        image.color = color;
    }

    private static void AddOutline(GameObject target, float distance = 2f)
    {
        Outline outline = target.GetComponent<Outline>() ?? target.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(distance, -distance);
        outline.useGraphicAlpha = true;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        return target.GetComponent<T>() ?? target.AddComponent<T>();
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
            throw new InvalidOperationException(
                $"Could not find '{name}' below '{root.name}'.");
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
