using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class LibrarianTeacherVerificationRedesignInstaller
{
    private const string ScenePath = "Assets/Scenes/LibrarianDashboard.unity";
    private const string DashboardFontPath = "Assets/Fonts/animeace2_reg SDF.asset";

    private static readonly Color Ink = new(0.045f, 0.045f, 0.045f, 1f);
    private static readonly Color Coral = new(0.953f, 0.420f, 0.404f, 1f);
    private static readonly Color Paper = new(0.985f, 0.985f, 0.985f, 1f);
    private static readonly Color Rule = new(0.78f, 0.78f, 0.78f, 1f);

    [MenuItem("The Noli/Apply Librarian Teacher Verification Redesign")]
    public static void ApplyRedesign()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        TMP_FontAsset dashboardFont =
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DashboardFontPath);

        GameObject verification = Find(roots, "Teacher Verification Redesign");
        GameObject title = Find(verification, "Teacher Verification Title");
        GameObject requestsTitle = Find(verification, "Account Creation Requests Title");
        GameObject applications = Find(verification, "Teacher Account Applications");
        GameObject content = EnsureContainer(
            verification.transform, "Teacher Verification Content");
        GameObject summaryRow = EnsureContainer(
            content.transform, "Teacher Verification Summary Row");
        GameObject tabsRow = EnsureContainer(
            content.transform, "Teacher Request Tabs Row");

        title.transform.SetParent(content.transform, false);
        requestsTitle.transform.SetParent(content.transform, false);
        applications.transform.SetParent(content.transform, false);
        title.transform.SetSiblingIndex(0);
        requestsTitle.transform.SetSiblingIndex(1);
        summaryRow.transform.SetSiblingIndex(2);
        tabsRow.transform.SetSiblingIndex(3);
        applications.transform.SetSiblingIndex(4);

        ConfigureVerificationRoot(verification, content);
        ConfigureTitles(title, requestsTitle);
        ConfigureSummaryRow(verification, summaryRow);
        ConfigureTabsRow(verification, tabsRow);
        ConfigureSectionTabs(roots);
        ConfigureApplicationsPanel(applications);
        ConfigureRequestTemplate(applications);
        StyleVerification(verification, dashboardFont);
        ValidateStructure(content, summaryRow, tabsRow, applications);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Applied the librarian Teacher Verification layout and palette redesign.");
    }

    private static void ConfigureVerificationRoot(
        GameObject verification,
        GameObject content)
    {
        SetImage(verification, Paper);
        ResetRect(content.GetComponent<RectTransform>());
        VerticalLayoutGroup layout = GetOrAdd<VerticalLayoutGroup>(content);
        layout.padding = new RectOffset(30, 30, 30, 30);
        layout.spacing = 15f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    private static void ConfigureTitles(GameObject title, GameObject requestsTitle)
    {
        SetLayout(title, minHeight: 44f, preferredHeight: 50f,
            flexibleHeight: 0f);
        TMP_Text titleText = title.GetComponent<TMP_Text>();
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.fontSize = 30f;
        titleText.fontStyle = FontStyles.Bold;

        SetLayout(requestsTitle, minHeight: 32f, preferredHeight: 38f,
            flexibleHeight: 0f);
        TMP_Text requestsText = requestsTitle.GetComponent<TMP_Text>();
        requestsText.alignment = TextAlignmentOptions.Center;
        requestsText.fontSize = 24f;
        requestsText.fontStyle = FontStyles.Bold;
    }

    private static void ConfigureSummaryRow(GameObject verification, GameObject row)
    {
        string[] cardNames =
        {
            "Pending Requests Summary",
            "Approved Accounts Summary",
            "Declined Requests Summary"
        };
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(row);
        layout.spacing = 15f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        SetLayout(row, minHeight: 92f, preferredHeight: 104f,
            flexibleHeight: 0f);

        for (int index = 0; index < cardNames.Length; index++)
        {
            GameObject card = Find(verification, cardNames[index]);
            card.transform.SetParent(row.transform, false);
            card.transform.SetSiblingIndex(index);
            SetImage(card, Paper);
            AddOutline(card);
            SetLayout(card, minWidth: 180f, flexibleWidth: 1f,
                flexibleHeight: 1f);
            TMP_Text value = card.GetComponentInChildren<TMP_Text>(true);
            if (value != null)
            {
                value.alignment = TextAlignmentOptions.Center;
                value.fontStyle = FontStyles.Bold;
                value.margin = new Vector4(8f, 5f, 8f, 5f);
            }
        }
    }

    private static void ConfigureTabsRow(GameObject verification, GameObject row)
    {
        HorizontalLayoutGroup layout = GetOrAdd<HorizontalLayoutGroup>(row);
        layout.spacing = 15f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        SetLayout(row, minHeight: 50f, preferredHeight: 56f,
            flexibleHeight: 0f);

        GameObject pending = Find(verification, "Pending Requests Tab");
        GameObject all = Find(verification, "All Requests Tab");
        pending.transform.SetParent(row.transform, false);
        all.transform.SetParent(row.transform, false);
        pending.transform.SetSiblingIndex(0);
        all.transform.SetSiblingIndex(1);
        ConfigureTab(pending, Coral);
        ConfigureTab(all, Paper);
    }

    private static void ConfigureTab(GameObject tab, Color color)
    {
        SetImage(tab, color);
        AddOutline(tab);
        SetLayout(tab, minWidth: 220f, flexibleWidth: 1f,
            flexibleHeight: 1f);
        TMP_Text label = tab.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.color = Ink;
            label.fontSize = 17f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
        }
    }

    private static void ConfigureSectionTabs(GameObject[] roots)
    {
        GameObject teacherTab = Find(roots, "Teacher Verification Tab Button");
        GameObject analyticsTab = Find(roots, "Global Analytics Tab Button");
        SetImage(teacherTab, Coral);
        SetImage(analyticsTab, Paper);
        AddOutline(teacherTab);
        AddOutline(analyticsTab);

        TMP_Text teacherLabel = teacherTab.GetComponentInChildren<TMP_Text>(true);
        TMP_Text analyticsLabel = analyticsTab.GetComponentInChildren<TMP_Text>(true);
        if (teacherLabel != null)
            teacherLabel.color = Ink;
        if (analyticsLabel != null)
            analyticsLabel.color = Ink;
    }

    private static void ConfigureApplicationsPanel(GameObject panel)
    {
        SetImage(panel, Paper);
        AddOutline(panel);
        SetLayout(panel, minHeight: 300f, preferredHeight: 420f,
            flexibleHeight: 1f);

        Transform[] rules = panel.transform.Cast<Transform>()
            .Where(child => child.name == "Rule")
            .ToArray();
        if (rules.Length < 2)
            throw new InvalidOperationException(
                "Teacher Account Applications requires two rule objects.");

        GameObject title = Find(panel, "Table Title");
        GameObject scrollView = Find(panel, "Teacher Request Scroll View");
        GameObject headerRow = EnsureContainer(
            panel.transform, "Teacher Request Header Row");
        string[] headerNames =
        {
            "TEACHER NAME Header", "EMAIL Header", "DATE SUBMITTED Header",
            "STATUS Header", "ACTIONS Header"
        };
        float[] widths = { 1.3f, 2f, 1.2f, 1f, 1.5f };
        for (int index = 0; index < headerNames.Length; index++)
        {
            GameObject header = Find(panel, headerNames[index]);
            header.transform.SetParent(headerRow.transform, false);
            header.transform.SetSiblingIndex(index);
            SetLayout(header, minWidth: 80f, flexibleWidth: widths[index],
                flexibleHeight: 1f);
            TMP_Text text = header.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 12f;
            text.fontStyle = FontStyles.Bold;
        }

        VerticalLayoutGroup panelLayout = GetOrAdd<VerticalLayoutGroup>(panel);
        panelLayout.padding = new RectOffset(20, 20, 16, 16);
        panelLayout.spacing = 8f;
        panelLayout.childAlignment = TextAnchor.UpperLeft;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        panelLayout.childForceExpandWidth = true;
        panelLayout.childForceExpandHeight = false;

        title.transform.SetSiblingIndex(0);
        rules[0].SetSiblingIndex(1);
        headerRow.transform.SetSiblingIndex(2);
        rules[1].SetSiblingIndex(3);
        scrollView.transform.SetSiblingIndex(4);
        SetLayout(title, minHeight: 34f, preferredHeight: 38f, flexibleHeight: 0f);
        TMP_Text tableTitle = title.GetComponent<TMP_Text>();
        tableTitle.alignment = TextAlignmentOptions.Center;
        tableTitle.fontSize = 19f;
        tableTitle.fontStyle = FontStyles.Bold;

        foreach (Transform rule in rules)
        {
            SetImage(rule.gameObject, Rule);
            SetLayout(rule.gameObject, minHeight: 1f, preferredHeight: 1f,
                flexibleHeight: 0f);
        }

        HorizontalLayoutGroup headerLayout = GetOrAdd<HorizontalLayoutGroup>(headerRow);
        headerLayout.padding = new RectOffset(8, 8, 0, 0);
        headerLayout.spacing = 8f;
        headerLayout.childAlignment = TextAnchor.MiddleCenter;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = true;
        headerLayout.childForceExpandHeight = true;
        SetLayout(headerRow, minHeight: 34f, preferredHeight: 40f,
            flexibleHeight: 0f);
        SetLayout(scrollView, minHeight: 150f, preferredHeight: 250f,
            flexibleHeight: 1f);
    }

    private static void ConfigureRequestTemplate(GameObject applications)
    {
        GameObject template = Find(applications, "Teacher Request Row Template");
        GameObject mainRow = EnsureContainer(
            template.transform, "Teacher Request Main Row");
        GameObject actions = EnsureContainer(
            mainRow.transform, "Teacher Request Actions");
        string[] fields = { "Teacher Name", "Email", "Date Submitted", "Status" };
        float[] widths = { 1.3f, 2f, 1.2f, 1f };
        for (int index = 0; index < fields.Length; index++)
        {
            GameObject field = Find(template, fields[index]);
            field.transform.SetParent(mainRow.transform, false);
            field.transform.SetSiblingIndex(index);
            SetLayout(field, minWidth: 80f, flexibleWidth: widths[index],
                flexibleHeight: 1f);
            TMP_Text text = field.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 9f;
            text.fontSizeMax = 12f;
            text.margin = new Vector4(3f, 2f, 3f, 2f);
        }

        actions.transform.SetSiblingIndex(4);
        SetLayout(actions, minWidth: 120f, flexibleWidth: 1.5f,
            flexibleHeight: 1f);
        HorizontalLayoutGroup actionsLayout = GetOrAdd<HorizontalLayoutGroup>(actions);
        actionsLayout.padding = new RectOffset(2, 2, 5, 5);
        actionsLayout.spacing = 8f;
        actionsLayout.childAlignment = TextAnchor.MiddleCenter;
        actionsLayout.childControlWidth = true;
        actionsLayout.childControlHeight = true;
        actionsLayout.childForceExpandWidth = true;
        actionsLayout.childForceExpandHeight = true;

        GameObject approve = Find(template, "Approve Button");
        GameObject decline = Find(template, "Decline Button");
        GameObject completed = Find(template, "Completed Action");
        approve.transform.SetParent(actions.transform, false);
        decline.transform.SetParent(actions.transform, false);
        completed.transform.SetParent(actions.transform, false);
        approve.transform.SetSiblingIndex(0);
        decline.transform.SetSiblingIndex(1);
        completed.transform.SetSiblingIndex(2);
        ConfigureAction(approve, Coral);
        ConfigureAction(decline, Paper);
        SetLayout(completed, minWidth: 100f, flexibleWidth: 1f,
            flexibleHeight: 1f);
        TMP_Text completedText = completed.GetComponent<TMP_Text>();
        completedText.alignment = TextAlignmentOptions.Center;
        completedText.enableAutoSizing = true;
        completedText.fontSizeMin = 9f;
        completedText.fontSizeMax = 12f;

        GameObject rule = Find(template, "Rule");
        rule.transform.SetParent(template.transform, false);
        mainRow.transform.SetSiblingIndex(0);
        rule.transform.SetSiblingIndex(1);
        SetImage(rule, Rule);
        SetLayout(rule, minHeight: 1f, preferredHeight: 1f, flexibleHeight: 0f);

        VerticalLayoutGroup templateLayout = GetOrAdd<VerticalLayoutGroup>(template);
        templateLayout.spacing = 0f;
        templateLayout.childAlignment = TextAnchor.UpperLeft;
        templateLayout.childControlWidth = true;
        templateLayout.childControlHeight = true;
        templateLayout.childForceExpandWidth = true;
        templateLayout.childForceExpandHeight = false;
        SetLayout(template, minHeight: 56f, preferredHeight: 62f,
            flexibleHeight: 0f);

        HorizontalLayoutGroup mainLayout = GetOrAdd<HorizontalLayoutGroup>(mainRow);
        mainLayout.padding = new RectOffset(8, 8, 0, 0);
        mainLayout.spacing = 8f;
        mainLayout.childAlignment = TextAnchor.MiddleCenter;
        mainLayout.childControlWidth = true;
        mainLayout.childControlHeight = true;
        mainLayout.childForceExpandWidth = true;
        mainLayout.childForceExpandHeight = true;
        SetLayout(mainRow, minHeight: 54f, preferredHeight: 60f,
            flexibleHeight: 0f);
    }

    private static void ConfigureAction(GameObject action, Color color)
    {
        SetImage(action, color);
        AddOutline(action, 1f);
        SetLayout(action, minWidth: 62f, flexibleWidth: 1f, flexibleHeight: 1f);
        TMP_Text label = action.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
            return;
        label.color = Ink;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 8f;
        label.fontSizeMax = 11f;
        label.alignment = TextAlignmentOptions.Center;
    }

    private static void StyleVerification(
        GameObject verification,
        TMP_FontAsset dashboardFont)
    {
        foreach (TMP_Text text in verification.GetComponentsInChildren<TMP_Text>(true))
        {
            if (dashboardFont != null)
                text.font = dashboardFont;
            text.color = Ink;
            text.overflowMode = TextOverflowModes.Truncate;
        }
        foreach (Button button in verification.GetComponentsInChildren<Button>(true))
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

    private static void ValidateStructure(
        GameObject content,
        GameObject summaryRow,
        GameObject tabsRow,
        GameObject applications)
    {
        if (content.transform.childCount != 5 ||
            summaryRow.transform.childCount != 3 ||
            tabsRow.transform.childCount != 2)
            throw new InvalidOperationException(
                "The Teacher Verification top-level layout is incomplete.");

        GameObject header = Find(applications, "Teacher Request Header Row");
        GameObject mainRow = Find(applications, "Teacher Request Main Row");
        GameObject actions = Find(applications, "Teacher Request Actions");
        if (header.transform.childCount != 5 ||
            mainRow.transform.childCount != 5 ||
            actions.transform.childCount != 3)
            throw new InvalidOperationException(
                "The Teacher Verification table layout is incomplete.");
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
