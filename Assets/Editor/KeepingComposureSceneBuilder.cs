using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class KeepingComposureSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Keeping Composure Minigame.unity";

    private const float Third = 1f / 3f;
    private const float VisualizerWidth = 2f / 9f;

    [MenuItem("Tools/The Noli/Minigames/Rebuild Keeping Composure Minigame")]
    public static void BuildScene()
    {
        Scene previousScene = SceneManager.GetActiveScene();
        bool wasViewingMinigame = previousScene.IsValid() && previousScene.path == ScenePath;
        bool canRestorePreviousScene = previousScene.IsValid() && previousScene.isLoaded &&
                                       !string.IsNullOrEmpty(previousScene.path);
        Scene loadedMinigame = SceneManager.GetSceneByPath(ScenePath);
        if (loadedMinigame.IsValid() && loadedMinigame.isLoaded)
            EditorSceneManager.CloseScene(loadedMinigame, true);

        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            canRestorePreviousScene ? NewSceneMode.Additive : NewSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        CreateCamera();
        MinigameMusicBuilder.Create(3);
        Canvas canvas = CreateCanvas();
        GameObject background = CreatePanel(canvas.transform, "Background", new Color(0.055f, 0.035f, 0.025f),
            Vector2.zero, Vector2.one, Vector2.zero);
        background.transform.SetAsFirstSibling();
        MinigameBackground.Apply(background.GetComponent<Image>());
        CreateAtmosphere(canvas.transform);
        KeepingComposureCharacterVisual damasoVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Keeping Composure Damaso.prefab");
        KeepingComposureCharacterVisual ibarraVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Keeping Composure Ibarra.prefab");

        GameObject controllerObject = new GameObject("Keeping Composure Minigame");
        SceneManager.MoveGameObjectToScene(controllerObject, scene);
        KeepingComposureMinigame game = controllerObject.AddComponent<KeepingComposureMinigame>();

        RectTransform header = CreateRect(canvas.transform, "Composure Header",
            new Vector2(0.25f, 0.86f), new Vector2(0.975f, 0.99f), Vector2.zero);
        ConfigureLayout<VerticalLayoutGroup>(header, 4f, expandWidth: true);
        TMP_Text title = CreateLayoutText(header, "Title", "KEEPING COMPOSURE", 48f, FontStyles.Bold, 58f);
        title.color = new Color(0.94f, 0.77f, 0.38f);
        TMP_Text subtitle = CreateLayoutText(header, "Subtitle", "Resist Fray Damaso's provocation",
            22f, FontStyles.Normal, 32f);
        subtitle.color = new Color(0.84f, 0.76f, 0.66f);

        GameObject encounterCard = CreatePanel(canvas.transform, "Damaso Encounter Card",
            new Color(0.12f, 0.075f, 0.055f, 0.98f),
            new Vector2(0.26f, 0.018f), new Vector2(2f * Third - 0.035f, 0.19f), Vector2.zero);
        AddOutline(encounterCard, new Color(0.42f, 0.26f, 0.14f), 4f);
        CreateEncounterCard(encounterCard.transform, out TMP_Text provocationText);

        GameObject challengeCard = CreatePanel(canvas.transform, "Composure Visualizer",
            new Color(0.075f, 0.075f, 0.065f, 0.98f),
            Vector2.zero, new Vector2(VisualizerWidth, 1f), Vector2.zero);
        AddOutline(challengeCard, new Color(0.35f, 0.31f, 0.20f), 4f);
        ConfigureLayout<VerticalLayoutGroup>(challengeCard.transform, 12f, new RectOffset(16, 16, 16, 16),
            expandWidth: true);
        TMP_Text instruction = CreateLayoutText(challengeCard.transform, "Instruction",
            "HOLD to RISE  •  RELEASE to FALL", 20f, FontStyles.Bold, 64f);
        instruction.color = new Color(0.90f, 0.82f, 0.64f);

        RectTransform meters = CreateLayoutRect(challengeCard.transform, "Meters Row");
        ConfigureLayout<HorizontalLayoutGroup>(meters, 16f, expandHeight: true);
        SetLayoutSize(meters, preferredHeight: 520f);

        RectTransform track = CreatePanel(meters, "Temper Track",
            new Color(0.035f, 0.032f, 0.028f, 1f), Vector2.zero, Vector2.one, Vector2.zero)
            .GetComponent<RectTransform>();
        AddOutline(track.gameObject, new Color(0.55f, 0.38f, 0.20f), 5f);
        SetLayoutSize(track, flexibleWidth: 2.2f);
        CreateTrackBands(track);

        RectTransform composureZone = CreatePanel(track, "Player Composure Zone",
            new Color(0.16f, 0.55f, 0.53f, 0.68f),
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 142f))
            .GetComponent<RectTransform>();
        composureZone.GetComponent<Image>().raycastTarget = false;
        AddOutline(composureZone.gameObject, new Color(0.30f, 0.95f, 0.78f), 4f);
        TMP_Text zoneLabel = CreateText(composureZone, "Control Label", "CONTROL", 17, FontStyles.Bold,
            Vector2.zero, Vector2.one, Vector2.zero);
        zoneLabel.color = new Color(0.86f, 1f, 0.95f);
        zoneLabel.raycastTarget = false;

        RectTransform marker = CreatePanel(track, "Damaso Provocation Marker",
            new Color(0.88f, 0.22f, 0.18f),
            new Vector2(0.25f, 0.5f), new Vector2(0.75f, 0.5f), new Vector2(0f, 62f))
            .GetComponent<RectTransform>();
        marker.GetComponent<Image>().raycastTarget = false;
        AddOutline(marker.gameObject, new Color(1f, 0.78f, 0.32f), 3f);
        TMP_Text baitLabel = CreateText(marker, "Bait Label", "BAIT", 18, FontStyles.Bold,
            Vector2.zero, Vector2.one, Vector2.zero);
        baitLabel.raycastTarget = false;

        Slider meter = CreateComposureMeter(meters, out TMP_Text meterValue);
        TMP_Text feedback = CreateLayoutText(challengeCard.transform, "Feedback", "Keep the bait inside your control.",
            21f, FontStyles.Bold, 64f);
        feedback.color = new Color(0.42f, 0.88f, 0.72f);

        RectTransform controls = CreateRect(canvas.transform, "Composure Controls",
            new Vector2(2f * Third, 0f), new Vector2(1f, Third), Vector2.zero);
        ConfigureLayout<VerticalLayoutGroup>(controls, 8f, new RectOffset(16, 16, 0, 0), expandWidth: true);
        RectTransform holdRow = CreateCenteredRow(controls, "Hold Button Row", 56f);
        Button holdButton = CreateButton(holdRow, "Hold To Rise Button", "HOLD TO RISE",
            new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.20f, 0.49f, 0.44f));
        SetLayoutSize(holdButton.transform, preferredWidth: 300f);
        TMP_Text holdLabel = holdButton.GetComponentInChildren<TMP_Text>();
        holdLabel.textWrappingMode = TextWrappingModes.NoWrap;
        EnableTextFit(holdLabel, 16f);
        ComposureHoldButton holdControl = holdButton.gameObject.AddComponent<ComposureHoldButton>();
        SerializedObject serializedHoldControl = new SerializedObject(holdControl);
        Set(serializedHoldControl, "minigame", game);
        serializedHoldControl.ApplyModifiedPropertiesWithoutUndo();

        TMP_Text keyboardHint = CreateLayoutText(controls, "Keyboard Hint", "SPACE  /  W  /  ↑",
            17f, FontStyles.Normal, 28f);
        keyboardHint.color = new Color(0.70f, 0.65f, 0.58f);

        GameObject resultPanel = CreateResultPanel(canvas.transform, game,
            out TMP_Text resultTitle, out TMP_Text resultBody);
        resultPanel.SetActive(false);

        SerializedObject serializedGame = new SerializedObject(game);
        Set(serializedGame, "temperTrack", track);
        Set(serializedGame, "provocationMarker", marker);
        Set(serializedGame, "composureZone", composureZone);
        Set(serializedGame, "composureZoneImage", composureZone.GetComponent<Image>());
        Set(serializedGame, "provocationMarkerImage", marker.GetComponent<Image>());
        Set(serializedGame, "composureMeter", meter);
        Set(serializedGame, "composureValueText", meterValue);
        Set(serializedGame, "instructionText", instruction);
        Set(serializedGame, "provocationText", provocationText);
        Set(serializedGame, "feedbackText", feedback);
        Set(serializedGame, "keyboardHint", keyboardHint.gameObject);
        Set(serializedGame, "resultPanel", resultPanel);
        Set(serializedGame, "resultTitleText", resultTitle);
        Set(serializedGame, "resultBodyText", resultBody);
        Set(serializedGame, "damasoVisual", damasoVisual);
        Set(serializedGame, "ibarraVisual", ibarraVisual);
        serializedGame.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        if (!wasViewingMinigame && canRestorePreviousScene)
            EditorSceneManager.CloseScene(scene, true);
        if (!wasViewingMinigame && canRestorePreviousScene)
            SceneManager.SetActiveScene(previousScene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built Keeping Composure minigame scene at {ScenePath}");
    }

    private static KeepingComposureCharacterVisual InstantiateCharacter(Transform parent, string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Could not load Keeping Composure character prefab at {prefabPath}.");
            return null;
        }

        GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        return character.GetComponent<KeepingComposureCharacterVisual>();
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.055f, 0.035f, 0.025f);
    }

    private static Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Minigame Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return canvas;
    }

    private static void CreateAtmosphere(Transform canvas)
    {
        GameObject topGlow = CreatePanel(canvas, "Warm Top Wash", new Color(0.30f, 0.14f, 0.05f, 0.34f),
            new Vector2(0f, 0.78f), new Vector2(1f, 1f), Vector2.zero);
        topGlow.GetComponent<Image>().raycastTarget = false;
        GameObject bottomShade = CreatePanel(canvas, "Bottom Shade", new Color(0.01f, 0.008f, 0.006f, 0.55f),
            new Vector2(0f, 0f), new Vector2(1f, 0.18f), Vector2.zero);
        bottomShade.GetComponent<Image>().raycastTarget = false;
    }

    private static void CreateEncounterCard(Transform parent, out TMP_Text provocationText)
    {
        ConfigureLayout<VerticalLayoutGroup>(parent, 10f, new RectOffset(24, 24, 16, 16), expandWidth: true);
        TMP_Text speaker = CreateLayoutText(parent, "Speaker Name", "FRAY DAMASO", 27f, FontStyles.Bold, 30f);
        speaker.color = new Color(0.95f, 0.68f, 0.30f);

        GameObject dialogueBox = CreatePanel(parent, "Provocation Dialogue",
            new Color(0.055f, 0.035f, 0.028f, 0.95f), Vector2.zero, Vector2.one, Vector2.zero);
        SetLayoutSize(dialogueBox.transform, preferredHeight: 72f);
        AddOutline(dialogueBox, new Color(0.36f, 0.22f, 0.12f), 3f);
        provocationText = CreateText(dialogueBox.transform, "Provocation Text",
            "“Any schoolboy knows that.”", 25, FontStyles.Italic,
            Vector2.zero, Vector2.one, new Vector2(-40f, -24f));
        EnableTextFit(provocationText, 16f);

        TMP_Text ibarra = CreateLayoutText(parent, "Ibarra State", "IBARRA  •  REMAIN CALM",
            20f, FontStyles.Bold, 26f);
        ibarra.color = new Color(0.42f, 0.85f, 0.72f);
    }

    private static void CreateTrackBands(RectTransform track)
    {
        GameObject upperPressure = CreatePanel(track, "Upper Pressure Tint", new Color(0.40f, 0.06f, 0.04f, 0.22f),
            new Vector2(0f, 0.67f), new Vector2(1f, 1f), Vector2.zero);
        upperPressure.GetComponent<Image>().raycastTarget = false;
        GameObject middlePressure = CreatePanel(track, "Middle Pressure Tint", new Color(0.42f, 0.25f, 0.05f, 0.12f),
            new Vector2(0f, 0.33f), new Vector2(1f, 0.67f), Vector2.zero);
        middlePressure.GetComponent<Image>().raycastTarget = false;
        GameObject lowerPressure = CreatePanel(track, "Lower Pressure Tint", new Color(0.08f, 0.27f, 0.20f, 0.14f),
            new Vector2(0f, 0f), new Vector2(1f, 0.33f), Vector2.zero);
        lowerPressure.GetComponent<Image>().raycastTarget = false;
    }

    private static Slider CreateComposureMeter(Transform parent, out TMP_Text valueText)
    {
        RectTransform column = CreateLayoutRect(parent, "Composure Column");
        ConfigureLayout<VerticalLayoutGroup>(column, 8f, expandWidth: true);
        SetLayoutSize(column, flexibleWidth: 1f);
        TMP_Text label = CreateLayoutText(column, "Composure Label", "COMPOSURE", 20f, FontStyles.Bold, 36f);
        label.color = new Color(0.85f, 0.80f, 0.66f);

        RectTransform meterRow = CreateCenteredRow(column, "Composure Meter Row", 390f);
        GameObject meterObject = CreatePanel(meterRow, "Composure Meter",
            new Color(0.035f, 0.032f, 0.028f, 1f), Vector2.zero, Vector2.one, Vector2.zero);
        SetLayoutSize(meterObject.transform, preferredWidth: 72f);
        AddOutline(meterObject, new Color(0.50f, 0.42f, 0.25f), 4f);
        Slider slider = meterObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.42f;
        slider.direction = Slider.Direction.BottomToTop;
        slider.interactable = false;
        slider.targetGraphic = meterObject.GetComponent<Image>();

        RectTransform fillArea = CreateRect(meterObject.transform, "Fill Area",
            new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.96f), Vector2.zero);
        RectTransform fill = CreatePanel(fillArea, "Composure Fill", new Color(0.18f, 0.75f, 0.58f),
            Vector2.zero, Vector2.one, Vector2.zero).GetComponent<RectTransform>();
        fill.GetComponent<Image>().raycastTarget = false;
        slider.fillRect = fill;

        valueText = CreateLayoutText(column, "Composure Value", "42%", 25f, FontStyles.Bold, 40f);
        valueText.color = new Color(0.42f, 0.90f, 0.70f);
        return slider;
    }

    private static GameObject CreateResultPanel(
        Transform canvas,
        KeepingComposureMinigame game,
        out TMP_Text resultTitle,
        out TMP_Text resultBody)
    {
        GameObject overlay = CreatePanel(canvas, "Result Panel", new Color(0.025f, 0.018f, 0.014f, 0.97f),
            Vector2.zero, Vector2.one, Vector2.zero);
        GameObject card = CreatePanel(overlay.transform, "Result Card", new Color(0.10f, 0.075f, 0.05f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(760f, 430f));
        AddOutline(card, new Color(0.68f, 0.49f, 0.23f), 5f);
        ConfigureLayout<VerticalLayoutGroup>(card.transform, 12f, new RectOffset(32, 32, 24, 24), expandWidth: true);
        resultTitle = CreateLayoutText(card.transform, "Result Title", "COMPOSURE KEPT", 42f, FontStyles.Bold, 72f);
        resultTitle.color = new Color(0.42f, 0.90f, 0.70f);
        resultBody = CreateLayoutText(card.transform, "Result Body",
            "You refused to give Fray Damaso the reaction he wanted.", 24f, FontStyles.Normal, 140f);
        RectTransform actionRow = CreateCenteredRow(card.transform, "Result Action Row", 76f);
        Button playAgain = CreateButton(actionRow, "Primary Action Button", "START",
            new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.24f, 0.48f, 0.40f));
        SetLayoutSize(playAgain.transform, preferredWidth: 330f);
        UnityEventTools.AddPersistentListener(playAgain.onClick, game.RestartGame);
        return overlay;
    }

    private static RectTransform CreateCenteredRow(Transform parent, string name, float height)
    {
        RectTransform row = CreateLayoutRect(parent, name);
        ConfigureLayout<HorizontalLayoutGroup>(row, 0f, expandHeight: true);
        SetLayoutSize(row, preferredHeight: height);
        return row;
    }

    private static RectTransform CreateLayoutRect(Transform parent, string name)
    {
        return CreateRect(parent, name, Vector2.zero, Vector2.one, Vector2.zero);
    }

    private static void ConfigureLayout<T>(Transform target, float spacing, RectOffset padding = null,
        bool expandWidth = false, bool expandHeight = false) where T : HorizontalOrVerticalLayoutGroup
    {
        T group = target.gameObject.AddComponent<T>();
        group.childAlignment = TextAnchor.MiddleCenter;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = expandWidth;
        group.childForceExpandHeight = expandHeight;
        group.spacing = spacing;
        if (padding != null)
            group.padding = padding;
    }

    private static void SetLayoutSize(Transform target, float preferredWidth = -1f, float preferredHeight = -1f,
        float flexibleWidth = -1f)
    {
        LayoutElement element = target.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = flexibleWidth >= 0f ? 0f : preferredWidth;
        element.preferredHeight = preferredHeight;
        element.flexibleWidth = flexibleWidth;
    }

    private static TMP_Text CreateLayoutText(Transform parent, string name, string value, float fontSize,
        FontStyles style, float height)
    {
        TMP_Text text = CreateText(parent, name, value, fontSize, style, Vector2.zero, Vector2.one, Vector2.zero);
        SetLayoutSize(text.transform, preferredHeight: height);
        EnableTextFit(text, fontSize * 0.55f);
        return text;
    }

    private static void EnableTextFit(TMP_Text text, float minimumSize)
    {
        text.fontSizeMin = minimumSize;
        text.fontSizeMax = text.fontSize;
        text.enableAutoSizing = true;
    }

    private static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax, size);
        return rect;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        SetRect(panel.GetComponent<RectTransform>(), anchorMin, anchorMax, size);
        return panel;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string name,
        string value,
        float size,
        FontStyles style,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 dimensions)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        SetRect(textObject.GetComponent<RectTransform>(), anchorMin, anchorMax, dimensions);
        return text;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchor,
        Vector2 dimensions,
        Color color)
    {
        GameObject buttonObject = CreatePanel(parent, name, color, anchor, anchor, dimensions);
        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.76f);
        colors.pressedColor = new Color(0.72f, 0.95f, 0.82f);
        button.colors = colors;
        TMP_Text text = CreateText(buttonObject.transform, "Label", label, 26, FontStyles.Bold,
            Vector2.zero, Vector2.one, Vector2.zero);
        text.raycastTarget = false;
        return button;
    }

    private static void AddOutline(GameObject target, Color color, float distance)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(distance, -distance);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void Set(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
            throw new System.MissingFieldException(serializedObject.targetObject.GetType().Name, propertyName);
        property.objectReferenceValue = value;
    }

    private static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(item => item.path == ScenePath))
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
