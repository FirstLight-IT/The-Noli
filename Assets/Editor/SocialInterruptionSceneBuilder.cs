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

    private const float Third = 1f / 3f;
    private const int KeySpacing = 12;
    private const float VisualizerWidth = 2f / 9f;
    private const float ContentCenter = (VisualizerWidth + 1f) / 2f;

    [MenuItem("Tools/The Noli/Minigames/Rebuild Social Interruption Minigame")]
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
        MinigameMusicBuilder.Create(1);
        Canvas canvas = CreateCanvas();
        GameObject background = CreatePanel(canvas.transform, "Background", new Color(0.035f, 0.025f, 0.065f),
            Vector2.zero, Vector2.one, Vector2.zero);
        background.transform.SetAsFirstSibling();
        MinigameBackground.Apply(background.GetComponent<Image>());
        SocialInterruptionCharacterVisual npcVisual = CreateCharacterVisual(canvas.transform, "Assets/Prefabs/UI/Damaso NPC.prefab");
        SocialInterruptionCharacterVisual playerVisual = CreateCharacterVisual(canvas.transform, "Assets/Prefabs/UI/Blond Man Player.prefab");

        GameObject gameObject = new GameObject("Social Interruption Minigame");
        SceneManager.MoveGameObjectToScene(gameObject, scene);
        SocialInterruptionMinigame game = gameObject.AddComponent<SocialInterruptionMinigame>();

        TMP_Text title = CreateText(canvas.transform, "Title", "SOCIAL INTERRUPTION", 48, FontStyles.Bold,
            new Vector2(VisualizerWidth, 0.93f), new Vector2(1f, 0.93f), new Vector2(-48f, 65f));
        title.color = new Color(0.96f, 0.81f, 0.38f);
        TMP_Text instruction = CreateText(canvas.transform, "Instruction",
            "Press both keys together — arrows or WASD — inside the frame", 23, FontStyles.Normal,
            new Vector2(VisualizerWidth, 0.865f), new Vector2(1f, 0.865f), new Vector2(-48f, 45f));
        TMP_Text chordCount = CreateText(canvas.transform, "Chord Count", "CHORD 1 / 5", 21, FontStyles.Bold,
            new Vector2(ContentCenter, 0.81f), new Vector2(ContentCenter, 0.81f), new Vector2(400f, 40f));

        GameObject highway = CreatePanel(canvas.transform, "Note Highway", new Color(0.08f, 0.06f, 0.13f, 0.98f),
            Vector2.zero, new Vector2(VisualizerWidth, 1f), Vector2.zero);
        RectMask2D mask = highway.AddComponent<RectMask2D>();
        mask.padding = new Vector4(8f, 8f, 8f, 8f);
        Outline outline = highway.AddComponent<Outline>();
        outline.effectColor = new Color(0.37f, 0.24f, 0.62f);
        outline.effectDistance = new Vector2(5f, -5f);

        RectTransform noteContainer = CreateRect(highway.transform, "Moving Notes",
            Vector2.zero, Vector2.one, Vector2.zero);
        RectTransform hitFrame = CreatePanel(highway.transform, "Hit Frame", Color.clear,
            new Vector2(0f, 0.72f), new Vector2(1f, 0.72f), new Vector2(-40f, 116f)).GetComponent<RectTransform>();
        hitFrame.GetComponent<Image>().raycastTarget = false;
        CreateFrameBorders(hitFrame, new Color(0.31f, 0.95f, 1f), 7f);
        CreateText(hitFrame, "Hit Label", "HIT", 18, FontStyles.Bold,
            new Vector2(0.16f, 0.82f), new Vector2(0.16f, 0.82f), new Vector2(70f, 30f)).color =
            new Color(0.51f, 0.96f, 1f);

        RectTransform chordTemplate = CreateRect(noteContainer, "Chord Template",
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-52f, 92f));
        HorizontalLayoutGroup chordLayout = chordTemplate.gameObject.AddComponent<HorizontalLayoutGroup>();
        chordLayout.spacing = 24f;
        chordLayout.childAlignment = TextAnchor.MiddleCenter;
        chordLayout.childControlWidth = true;
        chordLayout.childForceExpandWidth = false;
        chordLayout.childControlHeight = false;
        CreateChordKey(chordTemplate, "First Key", "←");
        CreateChordKey(chordTemplate, "Second Key", "Q");
        chordTemplate.gameObject.SetActive(false);

        TMP_Text feedback = CreateText(canvas.transform, "Feedback", string.Empty, 26, FontStyles.Bold,
            new Vector2(ContentCenter, 0.74f), new Vector2(ContentCenter, 0.74f), new Vector2(500f, 45f));

        RectTransform controls = CreateRect(canvas.transform, "Playable Controls",
            new Vector2(2f * Third, 0f), new Vector2(1f, Third), Vector2.zero);
        GameObject keypad = new GameObject("Keypad", typeof(RectTransform), typeof(AspectRatioFitter));
        keypad.transform.SetParent(controls, false);
        SetRect(keypad.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero);
        keypad.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        ConfigureLayout<VerticalLayoutGroup>(keypad, KeySpacing, new RectOffset(12, 12, 8, 8), expandWidth: true);
        AddLayoutSize(CreateLayoutObject(keypad.transform, "Top Space"), flexibleHeight: 0.5f);

        Transform topRow = CreateKeyRow(keypad.transform, "Top Row", horizontalPadding: KeySpacing / 2);
        AddLayoutSize(CreateLayoutObject(topRow, "Left Space"), flexibleWidth: 1f);
        CreateInputButton(topRow, "Up Button", "↑", game.PressUp);
        AddLayoutSize(CreateLayoutObject(topRow, "Right Space"), flexibleWidth: 1f);

        Transform middleRow = CreateKeyRow(keypad.transform, "Middle Row", horizontalPadding: KeySpacing / 2);
        CreateInputButton(middleRow, "Left Button", "←", game.PressLeft);
        CreateInputButton(middleRow, "Down Button", "↓", game.PressDown);
        CreateInputButton(middleRow, "Right Button", "→", game.PressRight);

        Transform bottomRow = CreateKeyRow(keypad.transform, "Bottom Row", horizontalPadding: 0);
        AddLayoutSize(CreateLayoutObject(bottomRow, "Left Space"), flexibleWidth: 0.5f);
        TMP_Text qButtonLabel = CreateInputButton(bottomRow, "Q Button", "Q", game.PressQ);
        TMP_Text eButtonLabel = CreateInputButton(bottomRow, "E Button", "E", game.PressE);
        AddLayoutSize(CreateLayoutObject(bottomRow, "Right Space"), flexibleWidth: 0.5f);

        AddLayoutSize(CreateLayoutObject(keypad.transform, "Bottom Space"), flexibleHeight: 0.5f);

        GameObject resultPanel = CreatePanel(canvas.transform, "Result Panel", new Color(0.04f, 0.03f, 0.08f, 0.98f),
            new Vector2(ContentCenter, 0.5f), new Vector2(ContentCenter, 0.5f), new Vector2(660f, 330f));
        TMP_Text resultText = CreateText(resultPanel.transform, "Result Text", "Interruption complete!", 38, FontStyles.Bold,
            new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(560f, 140f));
        Button playAgain = CreateButton(resultPanel.transform, "Primary Action Button", "START",
            new Vector2(0.5f, 0.25f), new Vector2(300f, 70f));
        resultPanel.SetActive(false);

        SerializedObject serializedGame = new SerializedObject(game);
        Set(serializedGame, "successClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Success2.mp3"));
        Set(serializedGame, "failClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Fail2.mp3"));
        Set(serializedGame, "noteContainer", noteContainer);
        Set(serializedGame, "hitFrame", hitFrame);
        Set(serializedGame, "chordTemplate", chordTemplate);
        Set(serializedGame, "chordCountText", chordCount);
        Set(serializedGame, "instructionText", instruction);
        Set(serializedGame, "feedbackText", feedback);
        Set(serializedGame, "resultPanel", resultPanel);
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
        SetRect(textObject.GetComponent<RectTransform>(), anchorMin, anchorMax, dimensions);
        return text;
    }

    private static void CreateChordKey(Transform parent, string name, string label)
    {
        GameObject key = CreatePanel(parent, name, new Color(0.31f, 0.20f, 0.48f),
            Vector2.zero, Vector2.zero, new Vector2(132f, 92f));
        key.AddComponent<LayoutElement>().preferredWidth = 132f;
        CreateText(key.transform, "Label", label, 43, FontStyles.Bold, Vector2.zero, Vector2.one, Vector2.zero);
    }

    private static void CreateFrameBorders(RectTransform parent, Color color, float thickness)
    {
        CreateBorder(parent, "Top Border", color,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, thickness));
        CreateBorder(parent, "Bottom Border", color,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, thickness));
        CreateBorder(parent, "Left Border", color,
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(thickness, 0f));
        CreateBorder(parent, "Right Border", color,
            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(thickness, 0f));
    }

    private static void CreateBorder(
        Transform parent,
        string name,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 size)
    {
        GameObject border = CreatePanel(parent, name, color, anchorMin, anchorMax, size);
        border.GetComponent<Image>().raycastTarget = false;
    }

    private static TMP_Text CreateInputButton(
        Transform parent, string name, string label, UnityEngine.Events.UnityAction action)
    {
        Button button = CreateButton(parent, name, label, Vector2.zero, Vector2.zero, labelSize: 42f);
        AddLayoutSize(button.gameObject, flexibleWidth: 1f);
        TMP_Text keyLabel = button.GetComponentInChildren<TMP_Text>();
        keyLabel.fontSizeMin = 18f;
        keyLabel.fontSizeMax = 42f;
        keyLabel.enableAutoSizing = true;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return keyLabel;
    }

    private static Button CreateButton(
        Transform parent, string name, string label, Vector2 anchor, Vector2 dimensions, float labelSize = 27f)
    {
        GameObject buttonObject = CreatePanel(parent, name, new Color(0.31f, 0.20f, 0.48f), anchor, anchor, dimensions);
        Button button = buttonObject.AddComponent<Button>();
        TMP_Text text = CreateText(buttonObject.transform, "Label", label, labelSize, FontStyles.Bold, Vector2.zero, Vector2.one, Vector2.zero);
        text.raycastTarget = false;
        return button;
    }

    private static GameObject CreateLayoutObject(Transform parent, string name)
    {
        GameObject layout = new GameObject(name, typeof(RectTransform));
        layout.transform.SetParent(parent, false);
        return layout;
    }

    private static Transform CreateKeyRow(Transform parent, string name, int horizontalPadding)
    {
        GameObject row = CreateLayoutObject(parent, name);
        ConfigureLayout<HorizontalLayoutGroup>(row, KeySpacing,
            new RectOffset(horizontalPadding, horizontalPadding, 0, 0), expandHeight: true);
        AddLayoutSize(row, flexibleHeight: 1f);
        return row.transform;
    }

    private static void ConfigureLayout<T>(
        GameObject target, float spacing, RectOffset padding = null,
        bool expandWidth = false, bool expandHeight = false) where T : HorizontalOrVerticalLayoutGroup
    {
        T group = target.AddComponent<T>();
        group.childAlignment = TextAnchor.MiddleCenter;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = expandWidth;
        group.childForceExpandHeight = expandHeight;
        group.spacing = spacing;
        if (padding != null)
            group.padding = padding;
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
