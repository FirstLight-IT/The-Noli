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

public static class GreetingEtiquetteSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Greeting Etiquette Minigame.unity";

    private const float ContentWidth = 2f / 3f;
    private const float VisualizerWidth = 2f / 9f;
    private const int KeySpacing = 12;

    [MenuItem("Tools/The Noli/Minigames/Rebuild Greeting Etiquette Minigame")]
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
        MinigameMusicBuilder.Create(2);
        Canvas canvas = CreateCanvas();
        GameObject background = CreatePanel(canvas.transform, "Background", new Color(0.025f, 0.045f, 0.055f),
            Vector2.zero, Vector2.one, Vector2.zero);
        background.transform.SetAsFirstSibling();
        MinigameBackground.Apply(background.GetComponent<Image>());
        CreateAtmosphere(canvas.transform);
        GreetingEtiquetteCharacterVisual gentlemanVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Greeting Etiquette Gentleman.prefab");
        GreetingEtiquetteCharacterVisual playerVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Greeting Etiquette Player.prefab");

        GameObject controllerObject = new GameObject("Greeting Etiquette Minigame");
        SceneManager.MoveGameObjectToScene(controllerObject, scene);
        GreetingEtiquetteMinigame game = controllerObject.AddComponent<GreetingEtiquetteMinigame>();

        GameObject header = CreateLayoutObject(canvas.transform, "Greeting Header");
        SetRect(header.GetComponent<RectTransform>(), new Vector2(0.06f, 0.8125f),
            new Vector2(ContentWidth - 0.06f, 0.8125f), new Vector2(0f, 108f));
        ConfigureLayout<VerticalLayoutGroup>(header, 4f, expandWidth: true);
        TMP_Text title = CreateText(header.transform, "Title", "GREETING ETIQUETTE", 48, FontStyles.Bold);
        title.color = new Color(0.95f, 0.77f, 0.34f);
        AddLayoutSize(title.gameObject, preferredHeight: 64f);
        TMP_Text subtitle = CreateText(header.transform, "Subtitle",
            "Observe. Remember. Return the greeting in order.", 22, FontStyles.Normal);
        subtitle.color = new Color(0.72f, 0.82f, 0.82f);
        AddLayoutSize(subtitle.gameObject, preferredHeight: 40f);

        GameObject playCard = CreatePanel(canvas.transform, "Greeting Pattern Card",
            new Color(0.055f, 0.085f, 0.095f, 0.98f),
            Vector2.zero, new Vector2(ContentWidth, 0.25f), Vector2.zero);
        AddOutline(playCard, new Color(0.44f, 0.32f, 0.16f), 5f);
        ConfigureLayout<VerticalLayoutGroup>(playCard, 4f, new RectOffset(24, 24, 12, 12), expandWidth: true);

        GameObject progress = CreateLayoutObject(playCard.transform, "Progress Row");
        ConfigureLayout<HorizontalLayoutGroup>(progress, 12f, expandHeight: true);
        AddLayoutSize(progress, preferredHeight: 30f, flexibleHeight: 1f);
        TMP_Text roundText = CreateText(progress.transform, "Round Progress", "GREETING 1 / 5", 24, FontStyles.Bold);
        roundText.color = new Color(0.95f, 0.78f, 0.36f);
        AddLayoutSize(roundText.gameObject, flexibleWidth: 1f);
        TMP_Text lengthText = CreateText(progress.transform, "Pattern Length", "3 KEY PATTERN", 20, FontStyles.Bold);
        lengthText.color = new Color(0.45f, 0.85f, 0.77f);
        AddLayoutSize(lengthText.gameObject, flexibleWidth: 1f);

        TMP_Text instruction = CreateText(playCard.transform, "Instruction", "Watch the greeting carefully", 27,
            FontStyles.Bold);
        AddLayoutSize(instruction.gameObject, preferredHeight: 40f, flexibleHeight: 1f);
        TMP_Text feedback = CreateText(playCard.transform, "Feedback", "Memorize each highlighted key.", 22,
            FontStyles.Bold);
        AddLayoutSize(feedback.gameObject, preferredHeight: 32f, flexibleHeight: 1f);
        TMP_Text inputHint = CreateText(playCard.transform, "Input Hint",
            "Keyboard: Arrow Keys + Q / E    |    Touch: Tap the keys", 17, FontStyles.Normal);
        inputHint.color = new Color(0.60f, 0.70f, 0.71f);
        AddLayoutSize(inputHint.gameObject, preferredHeight: 24f, flexibleHeight: 1f);

        GameObject visualizer = CreatePanel(canvas.transform, "Greeting Visualizer",
            new Color(0.025f, 0.045f, 0.052f, 0.92f),
            new Vector2(1f - VisualizerWidth, 0f), Vector2.one, Vector2.zero);
        AddOutline(visualizer, new Color(0.13f, 0.30f, 0.32f), 3f);

        GameObject keypad = new GameObject("Keypad", typeof(RectTransform), typeof(AspectRatioFitter));
        keypad.transform.SetParent(visualizer.transform, false);
        SetRect(keypad.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero);
        keypad.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        ConfigureLayout<VerticalLayoutGroup>(keypad, KeySpacing, new RectOffset(12, 12, 8, 8), expandWidth: true);
        AddLayoutSize(CreateLayoutObject(keypad.transform, "Top Space"), flexibleHeight: 0.5f);

        Transform topRow = CreateKeyRow(keypad.transform, "Top Row", horizontalPadding: KeySpacing / 2);
        AddLayoutSize(CreateLayoutObject(topRow, "Left Space"), flexibleWidth: 1f);
        Image up = CreateInputButton(topRow, "Up Key", "↑", game.PressUp);
        AddLayoutSize(CreateLayoutObject(topRow, "Right Space"), flexibleWidth: 1f);

        Transform middleRow = CreateKeyRow(keypad.transform, "Middle Row", horizontalPadding: KeySpacing / 2);
        Image left = CreateInputButton(middleRow, "Left Key", "←", game.PressLeft);
        Image down = CreateInputButton(middleRow, "Down Key", "↓", game.PressDown);
        Image right = CreateInputButton(middleRow, "Right Key", "→", game.PressRight);

        Transform bottomRow = CreateKeyRow(keypad.transform, "Bottom Row", horizontalPadding: 0);
        AddLayoutSize(CreateLayoutObject(bottomRow, "Left Space"), flexibleWidth: 0.5f);
        Image q = CreateInputButton(bottomRow, "Q Key", "Q", game.PressQ);
        Image e = CreateInputButton(bottomRow, "E Key", "E", game.PressE);
        AddLayoutSize(CreateLayoutObject(bottomRow, "Right Space"), flexibleWidth: 0.5f);

        AddLayoutSize(CreateLayoutObject(keypad.transform, "Bottom Space"), flexibleHeight: 0.5f);

        GameObject resultPanel = CreateResultPanel(canvas.transform, game,
            out TMP_Text resultTitle, out TMP_Text resultBody);
        resultPanel.SetActive(false);

        SerializedObject serializedGame = new SerializedObject(game);
        Set(serializedGame, "successClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Success2.mp3"));
        Set(serializedGame, "failClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Fail2.mp3"));
        Set(serializedGame, "upKey", up);
        Set(serializedGame, "downKey", down);
        Set(serializedGame, "leftKey", left);
        Set(serializedGame, "rightKey", right);
        Set(serializedGame, "qKey", q);
        Set(serializedGame, "eKey", e);
        Set(serializedGame, "roundText", roundText);
        Set(serializedGame, "sequenceLengthText", lengthText);
        Set(serializedGame, "instructionText", instruction);
        Set(serializedGame, "feedbackText", feedback);
        Set(serializedGame, "inputHint", inputHint);
        Set(serializedGame, "resultPanel", resultPanel);
        Set(serializedGame, "resultTitleText", resultTitle);
        Set(serializedGame, "resultBodyText", resultBody);
        Set(serializedGame, "gentlemanVisual", gentlemanVisual);
        Set(serializedGame, "playerVisual", playerVisual);
        serializedGame.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        if (!wasViewingMinigame && canRestorePreviousScene)
            EditorSceneManager.CloseScene(scene, true);
        if (!wasViewingMinigame && canRestorePreviousScene)
            SceneManager.SetActiveScene(previousScene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built Greeting Etiquette minigame scene at {ScenePath}");
    }

    private static GreetingEtiquetteCharacterVisual InstantiateCharacter(Transform parent, string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Could not load Greeting Etiquette character prefab at {prefabPath}.");
            return null;
        }

        GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        return character.GetComponent<GreetingEtiquetteCharacterVisual>();
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.045f, 0.055f);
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
        GameObject topWash = CreatePanel(canvas, "Warm Top Wash", new Color(0.30f, 0.16f, 0.04f, 0.25f),
            new Vector2(0f, 0.78f), new Vector2(1f, 1f), Vector2.zero);
        topWash.GetComponent<Image>().raycastTarget = false;
        GameObject bottomShade = CreatePanel(canvas, "Bottom Shade", new Color(0.008f, 0.018f, 0.022f, 0.55f),
            new Vector2(0f, 0f), new Vector2(1f, 0.18f), Vector2.zero);
        bottomShade.GetComponent<Image>().raycastTarget = false;
    }

    private static GameObject CreateResultPanel(
        Transform canvas,
        GreetingEtiquetteMinigame game,
        out TMP_Text resultTitle,
        out TMP_Text resultBody)
    {
        GameObject overlay = CreatePanel(canvas, "Result Panel", new Color(0.008f, 0.018f, 0.022f, 0.75f),
            Vector2.zero, Vector2.one, Vector2.zero);
        GameObject card = CreatePanel(overlay.transform, "Result Card", new Color(0.055f, 0.085f, 0.095f),
            new Vector2(0.12f, 0.5f), new Vector2(ContentWidth - 0.12f, 0.5f), new Vector2(0f, 430f));
        AddOutline(card, new Color(0.72f, 0.52f, 0.22f), 5f);
        ConfigureLayout<VerticalLayoutGroup>(card, 16f, new RectOffset(32, 32, 32, 32), expandWidth: true);
        resultTitle = CreateText(card.transform, "Result Title", "ETIQUETTE MASTERED", 42, FontStyles.Bold);
        resultTitle.color = new Color(0.40f, 0.88f, 0.70f);
        AddLayoutSize(resultTitle.gameObject, preferredHeight: 82f);
        resultBody = CreateText(card.transform, "Result Body",
            "You remembered and returned all five greeting patterns.", 24, FontStyles.Normal);
        AddLayoutSize(resultBody.gameObject, preferredHeight: 142f);
        GameObject actionRow = CreateLayoutObject(card.transform, "Result Action Row");
        ConfigureLayout<HorizontalLayoutGroup>(actionRow, 0f, expandHeight: true);
        AddLayoutSize(actionRow, preferredHeight: 76f);
        Button playAgain = CreateButton(actionRow.transform, "Primary Action Button", "START");
        AddLayoutSize(playAgain.gameObject, preferredWidth: 330f);
        UnityEventTools.AddPersistentListener(playAgain.onClick, game.RestartGame);
        return overlay;
    }

    private static Image CreateInputButton(
        Transform parent,
        string name,
        string label,
        UnityEngine.Events.UnityAction action)
    {
        Button button = CreateButton(parent, name, label, labelSize: 42f);
        AddLayoutSize(button.gameObject, flexibleWidth: 1f);
        TMP_Text keyLabel = button.GetComponentInChildren<TMP_Text>();
        keyLabel.fontSizeMin = 18f;
        keyLabel.fontSizeMax = 42f;
        keyLabel.enableAutoSizing = true;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button.GetComponent<Image>();
    }

    private static Button CreateButton(
        Transform parent, string name, string label, float labelSize = 25f)
    {
        GameObject buttonObject = CreatePanel(parent, name, new Color(0.20f, 0.16f, 0.27f),
            Vector2.zero, Vector2.one, Vector2.zero);
        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.78f);
        colors.pressedColor = new Color(0.75f, 0.94f, 0.86f);
        button.colors = colors;
        AddOutline(buttonObject, new Color(0.49f, 0.38f, 0.22f), 3f);
        TMP_Text text = CreateText(buttonObject.transform, "Label", label, labelSize, FontStyles.Bold);
        text.raycastTarget = false;
        return button;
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
        FontStyles style)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        SetRect(textObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero);
        return text;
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

    private static void AddLayoutSize(GameObject target, float preferredHeight = -1f,
        float flexibleWidth = -1f, float flexibleHeight = -1f, float preferredWidth = -1f)
    {
        LayoutElement element = target.AddComponent<LayoutElement>();
        element.preferredWidth = flexibleWidth >= 0f ? 0f : preferredWidth;
        element.preferredHeight = preferredHeight;
        element.flexibleWidth = flexibleWidth;
        element.flexibleHeight = flexibleHeight;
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
