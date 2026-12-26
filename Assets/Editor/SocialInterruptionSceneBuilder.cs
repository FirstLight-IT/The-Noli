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

public static class SocialInterruptionSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Social Interruption Minigame.unity";
    private const string ControlsPath = "Assets/Art/UI/Minigames/Minigame-Controls.png";

    private const int KeySpacing = 6;
    private const float VisualizerWidth = 2f / 9f;
    private const float ContentCenter = (VisualizerWidth + 1f) / 2f;
    private static readonly Color Cream = new Color(0.98f, 0.92f, 0.81f);
    private static readonly Color Ink = new Color(0.14f, 0.21f, 0.27f);
    private static readonly Color LaneYellow = new Color32(252, 206, 138, 255);

    [MenuItem("Tools/The Noli/Minigames/Rebuild Social Interruption Minigame")]
    public static void BuildScene()
    {
        Object[] controlsArt = AssetDatabase.LoadAllAssetsAtPath(ControlsPath);
        Sprite Art(int slice) => System.Array.Find(controlsArt,
            asset => asset is Sprite && asset.name == $"Minigame-Controls_{slice}") as Sprite;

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
        MinigameMusicBuilder.Create(1);
        Canvas canvas = CreateCanvas();
        GameObject background = CreatePanel(canvas.transform, "Background", new Color(0.035f, 0.025f, 0.065f),
            Vector2.zero, Vector2.one, Vector2.zero);
        background.transform.SetAsFirstSibling();
        MinigameBackground.Apply(background.GetComponent<Image>());
        SocialInterruptionCharacterVisual npcVisual = CreateCharacterVisual(canvas.transform, "Assets/Prefabs/UI/Damaso NPC.prefab");
        SocialInterruptionCharacterVisual playerVisual = CreateCharacterVisual(canvas.transform, "Assets/Prefabs/UI/Blond Man Player.prefab");
        CreateArtwork(canvas.transform, "Parchment Controls Backing", Art(13),
            new Vector2(-0.012f, -0.24f), new Vector2(1.065f, 0.41f));

        GameObject gameObject = new GameObject("Social Interruption Minigame");
        SceneManager.MoveGameObjectToScene(gameObject, scene);
        SocialInterruptionMinigame game = gameObject.AddComponent<SocialInterruptionMinigame>();

        TMP_Text title = CreateText(canvas.transform, "Title", "SOCIAL INTERRUPTION", 48, FontStyles.Bold,
            new Vector2(VisualizerWidth, 0.93f), new Vector2(1f, 0.93f), new Vector2(-48f, 65f));
        title.color = Cream;
        TMP_Text instruction = CreateText(canvas.transform, "Instruction",
            "Press both keys together — arrows or WASD — inside the frame", 23, FontStyles.Normal,
            new Vector2(VisualizerWidth, 0.865f), new Vector2(1f, 0.865f), new Vector2(-48f, 45f));
        instruction.color = Cream;

        RectTransform highwayBounds = CreateRect(canvas.transform, "Note Highway Bounds",
            new Vector2(0.056f, 0.12f), new Vector2(0.198f, 0.95f), Vector2.zero);
        highwayBounds.anchoredPosition = new Vector2(76f, 3f);
        RectTransform highway = CreateRect(highwayBounds, "Note Highway", Vector2.zero, Vector2.one, Vector2.zero);
        Sprite frameArt = Art(3);
        AspectRatioFitter highwayFit = highway.gameObject.AddComponent<AspectRatioFitter>();
        highwayFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        highwayFit.aspectRatio = frameArt.rect.width / frameArt.rect.height;
        // The frame covers the edges of both editable color fills.
        GameObject laneFill = CreatePanel(highway, "Note Lane Fill", LaneYellow,
            new Vector2(0.083f, 0.012f), new Vector2(0.905f, 0.698f), Vector2.zero);
        laneFill.GetComponent<Image>().raycastTarget = false;
        GameObject hitZone = CreatePanel(highway, "Hit Frame", LaneYellow,
            new Vector2(0.083f, 0.705f), new Vector2(0.905f, 0.848f), Vector2.zero);
        hitZone.GetComponent<Image>().raycastTarget = false;
        CreateArtwork(highway, "Note Lane Frame", frameArt, Vector2.zero, Vector2.one);
        RectTransform noteContainer = CreateRect(highway.transform, "Moving Notes",
            new Vector2(0.1f, 0.028f), new Vector2(0.888f, 0.843f), Vector2.zero);
        noteContainer.gameObject.AddComponent<RectMask2D>();
        TMP_Text chordCount = CreateText(highway, "Chord Count", "CHORD 1 / 5", 25, FontStyles.Bold,
            new Vector2(0.1f, 0.921f), new Vector2(0.888f, 0.921f), new Vector2(0f, 36f));
        chordCount.color = Ink;
        FitLabel(chordCount, 25f);

        RectTransform chordTemplate = CreateRect(noteContainer, "Chord Template",
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 73f));
        ConfigureLayout<HorizontalLayoutGroup>(chordTemplate.gameObject, 3f, expandHeight: true);
        CreateChordKey(chordTemplate, "First Key", "←", Art(12));
        CreateChordKey(chordTemplate, "Second Key", "Q", Art(12));
        chordTemplate.gameObject.SetActive(false);

        TMP_Text feedback = CreateText(canvas.transform, "Feedback", string.Empty, 26, FontStyles.Bold,
            new Vector2(ContentCenter, 0.74f), new Vector2(ContentCenter, 0.74f), new Vector2(500f, 45f));

        RectTransform controls = CreateRect(canvas.transform, "Playable Controls",
            new Vector2(0.752f, 0.03f), new Vector2(0.984f, 0.353f), Vector2.zero);
        GameObject keypad = new GameObject("Keypad", typeof(RectTransform), typeof(AspectRatioFitter));
        keypad.transform.SetParent(controls, false);
        SetRect(keypad.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero);
        AspectRatioFitter keypadFit = keypad.GetComponent<AspectRatioFitter>();
        keypadFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        keypadFit.aspectRatio = 1.26f;
        ConfigureLayout<VerticalLayoutGroup>(keypad, KeySpacing, expandWidth: true);

        Transform topRow = CreateKeyRow(keypad.transform, "Top Row");
        AddLayoutSize(CreateLayoutObject(topRow, "Left Space"), flexibleWidth: 1f);
        CreateInputButton(topRow, "Up Button", Art(0), game.PressUp);
        AddLayoutSize(CreateLayoutObject(topRow, "Right Space"), flexibleWidth: 1f);

        Transform middleRow = CreateKeyRow(keypad.transform, "Middle Row");
        CreateInputButton(middleRow, "Left Button", Art(5), game.PressLeft);
        CreateInputButton(middleRow, "Down Button", Art(6), game.PressDown);
        CreateInputButton(middleRow, "Right Button", Art(7), game.PressRight);

        Transform bottomRow = CreateKeyRow(keypad.transform, "Bottom Row");
        AddLayoutSize(CreateLayoutObject(bottomRow, "Left Space"), flexibleWidth: 0.5f);
        TMP_Text qButtonLabel = CreateInputButton(bottomRow, "Q Button", Art(9), game.PressQ, "Q");
        TMP_Text eButtonLabel = CreateInputButton(bottomRow, "E Button", Art(9), game.PressE, "E");
        AddLayoutSize(CreateLayoutObject(bottomRow, "Right Space"), flexibleWidth: 0.5f);

        Color cardColor = new Color32(41, 42, 44, 255);
        Color cardOrange = new Color32(251, 176, 64, 255);
        GameObject resultPanel = CreatePanel(canvas.transform, "Result Panel", new Color(0f, 0f, 0f, 0.58f),
            Vector2.zero, Vector2.one, Vector2.zero);
        GameObject resultCard = CreatePanel(resultPanel.transform, "Result Card", cardColor,
            new Vector2(0.30f, 0.5f), new Vector2(0.70f, 0.5f), new Vector2(0f, 360f));
        TMP_Text resultTitle = CreateText(resultCard.transform, "Result Title", "SOCIAL INTERRUPTION", 42, FontStyles.Normal,
            new Vector2(0f, 0.7972222f), new Vector2(1f, 0.7972222f), new Vector2(-56f, 54f));
        resultTitle.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/MaragsaDisplay-GO6PD SDF.asset");
        resultTitle.color = cardOrange;
        FitLabel(resultTitle, 42f);
        TMP_Text resultText = CreateText(resultCard.transform, "Result Body", "Press E or START to begin.", 24, FontStyles.Normal,
            new Vector2(0f, 0.5083333f), new Vector2(1f, 0.5083333f), new Vector2(-56f, 126f));
        FitLabel(resultText, 24f);
        Button playAgain = CreateButton(resultCard.transform, "Primary Action Button", "START",
            new Vector2(0.5f, 0.2111111f), new Vector2(270f, 60f));
        playAgain.image.color = cardOrange;
        playAgain.GetComponentInChildren<TMP_Text>().color = cardColor;
        resultPanel.SetActive(false);

        SerializedObject serializedGame = new SerializedObject(game);
        Set(serializedGame, "successClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Success2.mp3"));
        Set(serializedGame, "failClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Fail2.mp3"));
        Set(serializedGame, "noteContainer", noteContainer);
        Set(serializedGame, "hitFrame", hitZone.GetComponent<RectTransform>());
        Set(serializedGame, "chordTemplate", chordTemplate);
        Set(serializedGame, "titleText", title);
        Set(serializedGame, "chordCountText", chordCount);
        Set(serializedGame, "instructionText", instruction);
        Set(serializedGame, "feedbackText", feedback);
        Set(serializedGame, "resultPanel", resultPanel);
        Set(serializedGame, "resultTitleText", resultTitle);
        Set(serializedGame, "resultText", resultText);
        Set(serializedGame, "playAgainButton", playAgain);
        Set(serializedGame, "qButtonLabel", qButtonLabel);
        Set(serializedGame, "eButtonLabel", eButtonLabel);
        Set(serializedGame, "playerVisual", playerVisual);
        Set(serializedGame, "npcVisual", npcVisual);
        serializedGame.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        if (!wasViewingMinigame && canRestorePreviousScene)
            EditorSceneManager.CloseScene(scene, true);
        if (!wasViewingMinigame && canRestorePreviousScene)
            SceneManager.SetActiveScene(previousScene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built Social Interruption minigame scene at {ScenePath}");
    }

    private static SocialInterruptionCharacterVisual CreateCharacterVisual(Transform parent, string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Could not load Social Interruption character prefab at {prefabPath}.");
            return null;
        }

        GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        return character.GetComponent<SocialInterruptionCharacterVisual>();
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.025f, 0.065f);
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

    private static RectTransform CreateArtwork(Transform parent, string name, Sprite sprite, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 size = default, bool preserveAspect = false)
    {
        GameObject artwork = CreatePanel(parent, name, Color.white, anchorMin, anchorMax, size);
        Image image = artwork.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        return artwork.GetComponent<RectTransform>();
    }

    private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 dimensions)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        SetRect(textObject.GetComponent<RectTransform>(), anchorMin, anchorMax, dimensions);
        return text;
    }

    private static void CreateChordKey(Transform parent, string name, string label, Sprite sprite)
    {
        RectTransform key = CreateArtwork(parent, name, sprite,
            Vector2.zero, Vector2.zero, new Vector2(99f, 73f), preserveAspect: true);
        key.gameObject.AddComponent<LayoutElement>().preferredWidth = key.sizeDelta.x;
        TMP_Text noteLabel = CreateText(key, "Label", label, 38, FontStyles.Bold, Vector2.zero, Vector2.one, Vector2.zero);
        noteLabel.color = Ink;
        FitLabel(noteLabel, 38f);
    }

    private static TMP_Text CreateInputButton(
        Transform parent, string name, Sprite sprite, UnityEngine.Events.UnityAction action, string label = null)
    {
        Button button = CreateButton(parent, name, label, Vector2.zero, Vector2.zero, labelSize: 42f);
        button.image.sprite = sprite;
        button.image.color = Color.white;
        button.image.preserveAspect = true;
        AddLayoutSize(button.gameObject, flexibleWidth: 1f);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        if (label == null)
            return null;

        TMP_Text keyLabel = button.GetComponentInChildren<TMP_Text>();
        keyLabel.color = Ink;
        FitLabel(keyLabel, 42f);
        return keyLabel;
    }

    private static void FitLabel(TMP_Text label, float maxSize)
    {
        label.fontSizeMin = 18f;
        label.fontSizeMax = maxSize;
        label.enableAutoSizing = true;
    }

    private static Button CreateButton(
        Transform parent, string name, string label, Vector2 anchor, Vector2 dimensions, float labelSize = 27f)
    {
        GameObject buttonObject = CreatePanel(parent, name, new Color(0.31f, 0.20f, 0.48f), anchor, anchor, dimensions);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        if (label != null)
            CreateText(buttonObject.transform, "Label", label, labelSize, FontStyles.Bold, Vector2.zero, Vector2.one, Vector2.zero);
        return button;
    }

    private static GameObject CreateLayoutObject(Transform parent, string name)
    {
        GameObject layout = new GameObject(name, typeof(RectTransform));
        layout.transform.SetParent(parent, false);
        return layout;
    }

    private static Transform CreateKeyRow(Transform parent, string name)
    {
        GameObject row = CreateLayoutObject(parent, name);
        ConfigureLayout<HorizontalLayoutGroup>(row, KeySpacing, expandHeight: true);
        AddLayoutSize(row, flexibleHeight: 1f);
        return row.transform;
    }

    private static void ConfigureLayout<T>(
        GameObject target, float spacing,
        bool expandWidth = false, bool expandHeight = false) where T : HorizontalOrVerticalLayoutGroup
    {
        T group = target.AddComponent<T>();
        group.childAlignment = TextAnchor.MiddleCenter;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = expandWidth;
        group.childForceExpandHeight = expandHeight;
        group.spacing = spacing;
    }

    private static void AddLayoutSize(GameObject target, float flexibleWidth = -1f, float flexibleHeight = -1f)
    {
        LayoutElement element = target.AddComponent<LayoutElement>();
        if (flexibleWidth >= 0f)
            element.preferredWidth = 0f;
        element.flexibleWidth = flexibleWidth;
        element.flexibleHeight = flexibleHeight;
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
        serializedObject.FindProperty(propertyName).objectReferenceValue = value;
    }

    private static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(item => item.path == ScenePath))
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
