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
    private const string ControlsPath = "Assets/Art/UI/Minigames/Minigame-Controls.png";

    [MenuItem("Tools/The Noli/Minigames/Rebuild Keeping Composure Minigame")]
    public static void BuildScene()
    {
        Object[] controlsArt = AssetDatabase.LoadAllAssetsAtPath(ControlsPath);
        Sprite Art(int slice)
        {
            Sprite sprite = System.Array.Find(controlsArt,
                asset => asset is Sprite && asset.name == $"Minigame-Controls_{slice}") as Sprite;
            if (sprite == null)
                throw new System.InvalidOperationException($"Could not load minigame controls sprite {slice}.");
            return sprite;
        }
        Sprite backingArt = Art(13);
        Sprite gaugeArt = Art(2);
        Sprite meterArt = Art(1);
        Sprite baitArt = Art(11);
        Sprite buttonArt = Art(10);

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
        KeepingComposureCharacterVisual damasoVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Keeping Composure Damaso.prefab");
        KeepingComposureCharacterVisual ibarraVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Keeping Composure Ibarra.prefab");
        CreateArtwork(canvas.transform, "Parchment Controls Backing", backingArt,
            new Vector2(-0.012f, -0.24f), new Vector2(1.065f, 0.41f));

        GameObject controllerObject = new GameObject("Keeping Composure Minigame");
        SceneManager.MoveGameObjectToScene(controllerObject, scene);
        KeepingComposureMinigame game = controllerObject.AddComponent<KeepingComposureMinigame>();

        RectTransform header = CreateRect(canvas.transform, "Composure Header",
            new Vector2(0.27f, 0.79f), new Vector2(0.72f, 0.99f), Vector2.zero);
        ConfigureLayout<VerticalLayoutGroup>(header, 4f, expandWidth: true);
        TMP_Text title = CreateLayoutText(header, "Title", "KEEPING COMPOSURE", 48f, FontStyles.Bold, 58f);
        title.color = new Color(0.94f, 0.77f, 0.38f);
        TMP_Text subtitle = CreateLayoutText(header, "Subtitle", "Resist Fray Damaso's provocation",
            22f, FontStyles.Normal, 32f);
        subtitle.color = new Color(0.84f, 0.76f, 0.66f);
        TMP_Text instruction = CreateLayoutText(header, "Instruction",
            "HOLD to RISE  •  RELEASE to FALL", 20f, FontStyles.Bold, 30f);
        instruction.color = new Color(0.90f, 0.82f, 0.64f);
        TMP_Text feedback = CreateLayoutText(header, "Feedback", "Keep the gold smiley inside the bar.",
            21f, FontStyles.Bold, 28f);
        feedback.color = new Color(0.90f, 0.82f, 0.64f);
        TMP_Text keyboardHint = CreateLayoutText(header, "Keyboard Hint", "SPACE  /  W  /  ↑",
            17f, FontStyles.Normal, 23f);
        keyboardHint.color = new Color(0.84f, 0.76f, 0.66f);

        GameObject encounterCard = CreatePanel(canvas.transform, "Damaso Encounter Card",
            new Color(0.12f, 0.075f, 0.055f, 0.98f),
            new Vector2(0.26f, 0.052f), new Vector2(0.6316667f, 0.224f), Vector2.zero);
        AddOutline(encounterCard, new Color(0.42f, 0.26f, 0.14f), 4f);
        CreateEncounterCard(encounterCard.transform, out TMP_Text speakerName, out TMP_Text provocationText,
            out TMP_Text ibarraState);

        RectTransform gaugeBounds = CreateRect(canvas.transform, "Composure Gauge Bounds",
            new Vector2(0.056f, 0.12f), new Vector2(0.198f, 0.95f), Vector2.zero);
        gaugeBounds.anchoredPosition = new Vector2(76f, 3f);
        RectTransform gauge = CreateRect(gaugeBounds, "Composure Gauge", Vector2.zero, Vector2.one, Vector2.zero);
        AspectRatioFitter gaugeFit = gauge.gameObject.AddComponent<AspectRatioFitter>();
        gaugeFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        gaugeFit.aspectRatio = gaugeArt.rect.width / gaugeArt.rect.height;
        Slider meter = CreateComposureMeter(gauge, meterArt);
        RectTransform track = CreatePanel(gauge, "Temper Track", new Color32(252, 206, 138, 255),
            new Vector2(0.365f, 0.014f), new Vector2(0.902f, 0.986f), Vector2.zero)
            .GetComponent<RectTransform>();
        track.GetComponent<Image>().raycastTarget = false;

        RectTransform composureZone = CreatePanel(track, "Player Composure Zone",
            new Color32(109, 126, 144, 187),
            new Vector2(0.065f, 0.3807692f), new Vector2(0.935f, 0.6192308f), Vector2.zero)
            .GetComponent<RectTransform>();
        composureZone.GetComponent<Image>().raycastTarget = false;
        Image bait = CreateArtwork(track, "Damaso Provocation Marker", baitArt,
            new Vector2(0.02f, 0.4403846f), new Vector2(0.98f, 0.5596154f));
        bait.preserveAspect = true;
        CreateArtwork(gauge, "Composure Gauge Frame", gaugeArt, Vector2.zero, Vector2.one);

        RectTransform controls = CreateRect(canvas.transform, "Composure Controls",
            new Vector2(0.752f, 0.03f), new Vector2(0.984f, 0.353f), Vector2.zero);
        Image holdImage = CreateArtwork(controls, "Hold To Rise Button", buttonArt,
            new Vector2(0.045f, 0.05f), new Vector2(0.955f, 0.95f));
        holdImage.raycastTarget = true;
        holdImage.preserveAspect = true;
        Button holdButton = holdImage.gameObject.AddComponent<Button>();
        holdButton.targetGraphic = holdImage;
        ComposureHoldButton holdControl = holdImage.gameObject.AddComponent<ComposureHoldButton>();
        SerializedObject serializedHoldControl = new SerializedObject(holdControl);
        Set(serializedHoldControl, "minigame", game);
        serializedHoldControl.ApplyModifiedPropertiesWithoutUndo();

        GameObject resultPanel = CreateResultPanel(canvas.transform, game,
            out TMP_Text resultTitle, out TMP_Text resultBody);
        resultPanel.SetActive(false);

        SerializedObject serializedGame = new SerializedObject(game);
        Set(serializedGame, "temperTrack", track);
        Set(serializedGame, "provocationMarker", bait.rectTransform);
        Set(serializedGame, "composureZone", composureZone);
        Set(serializedGame, "composureZoneImage", composureZone.GetComponent<Image>());
        Set(serializedGame, "composureMeter", meter);
        Set(serializedGame, "titleText", title);
        Set(serializedGame, "subtitleText", subtitle);
        Set(serializedGame, "speakerNameText", speakerName);
        Set(serializedGame, "ibarraStateText", ibarraState);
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

    private static void CreateEncounterCard(Transform parent, out TMP_Text speakerName, out TMP_Text provocationText,
        out TMP_Text ibarraState)
    {
        ConfigureLayout<VerticalLayoutGroup>(parent, 10f, new RectOffset(24, 24, 16, 16), expandWidth: true);
        speakerName = CreateLayoutText(parent, "Speaker Name", "FRAY DAMASO", 27f, FontStyles.Bold, 30f);
        speakerName.color = new Color(0.95f, 0.68f, 0.30f);

        GameObject dialogueBox = CreatePanel(parent, "Provocation Dialogue",
            new Color(0.055f, 0.035f, 0.028f, 0.95f), Vector2.zero, Vector2.one, Vector2.zero);
        SetLayoutSize(dialogueBox.transform, preferredHeight: 72f);
        AddOutline(dialogueBox, new Color(0.36f, 0.22f, 0.12f), 3f);
        provocationText = CreateText(dialogueBox.transform, "Provocation Text",
            "“Any schoolboy knows that.”", 25, FontStyles.Italic,
            Vector2.zero, Vector2.one, new Vector2(-40f, -24f));
        EnableTextFit(provocationText, 16f);

        ibarraState = CreateLayoutText(parent, "Ibarra State", "IBARRA  •  REMAIN CALM",
            20f, FontStyles.Bold, 26f);
        ibarraState.color = new Color(0.42f, 0.85f, 0.72f);
    }

    private static Slider CreateComposureMeter(Transform parent, Sprite meterArt)
    {
        GameObject meterObject = CreateArtwork(parent, "Composure Meter", meterArt,
            new Vector2(0.191f, 0.014f), new Vector2(0.191f, 0.986f)).gameObject;
        AspectRatioFitter meterFit = meterObject.AddComponent<AspectRatioFitter>();
        meterFit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        meterFit.aspectRatio = meterArt.rect.width / meterArt.rect.height;
        Slider slider = meterObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.BottomToTop;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        RectTransform fillArea = CreateRect(meterObject.transform, "Fill Area",
            Vector2.zero, Vector2.one, Vector2.zero);
        RectTransform fill = CreatePanel(fillArea, "Composure Fill", new Color32(126, 154, 180, 255),
            Vector2.zero, Vector2.one, Vector2.zero).GetComponent<RectTransform>();
        fill.GetComponent<Image>().raycastTarget = false;
        slider.fillRect = fill;
        slider.value = 0.42f;
        return slider;
    }

    private static GameObject CreateResultPanel(
        Transform canvas,
        KeepingComposureMinigame game,
        out TMP_Text resultTitle,
        out TMP_Text resultBody)
    {
        Color cardColor = new Color32(41, 42, 44, 255);
        Color cardOrange = new Color32(251, 176, 64, 255);
        GameObject overlay = CreatePanel(canvas, "Result Panel", new Color(0f, 0f, 0f, 0.58f),
            Vector2.zero, Vector2.one, Vector2.zero);
        GameObject card = CreatePanel(overlay.transform, "Result Card", cardColor,
            new Vector2(0.30f, 0.5f), new Vector2(0.70f, 0.5f), new Vector2(0f, 360f));
        ConfigureLayout<VerticalLayoutGroup>(card.transform, 14f, new RectOffset(28, 28, 28, 28), expandWidth: true);
        resultTitle = CreateLayoutText(card.transform, "Result Title", "COMPOSURE KEPT", 42f, FontStyles.Normal, 54f);
        resultTitle.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/MaragsaDisplay-GO6PD SDF.asset");
        resultTitle.color = cardOrange;
        resultBody = CreateLayoutText(card.transform, "Result Body",
            "You refused to give Fray Damaso the reaction he wanted.", 24f, FontStyles.Normal, 126f);
        RectTransform actionRow = CreateCenteredRow(card.transform, "Result Action Row", 60f);
        Button playAgain = CreateButton(actionRow, "Primary Action Button", "START",
            new Vector2(0.5f, 0.5f), Vector2.zero, cardOrange);
        playAgain.GetComponentInChildren<TMP_Text>().color = cardColor;
        SetLayoutSize(playAgain.transform, preferredWidth: 270f);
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

    private static Image CreateArtwork(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject panel = CreatePanel(parent, name, Color.white, anchorMin, anchorMax, Vector2.zero);
        Image image = panel.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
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
        button.targetGraphic = buttonObject.GetComponent<Image>();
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
