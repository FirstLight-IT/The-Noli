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

    private const string ControlsPath = "Assets/Art/UI/Minigames/Minigame-Controls.png";
    private const string BubblePath = "Assets/Art/UI/Minigames/mingame-speechbubble.png";
    private const int KeySpacing = 6;
    private static readonly Color Cream = new Color(0.98f, 0.92f, 0.81f);
    private static readonly Color Ink = new Color(0.14f, 0.21f, 0.27f);

    [MenuItem("Tools/The Noli/Minigames/Rebuild Greeting Etiquette Minigame")]
    public static void BuildScene()
    {
        Object[] controls = AssetDatabase.LoadAllAssetsAtPath(ControlsPath);
        Sprite Art(int slice) => FindSprite(controls, $"Minigame-Controls_{slice}");
        Object[] bubbleArt = AssetDatabase.LoadAllAssetsAtPath(BubblePath);
        var bubbleFrames = new Sprite[4];
        for (int i = 0; i < bubbleFrames.Length; i++)
            bubbleFrames[i] = FindSprite(bubbleArt, $"mingame-speechbubble_{i}");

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
        GreetingEtiquetteCharacterVisual gentlemanVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Greeting Etiquette Gentleman.prefab");
        GreetingEtiquetteCharacterVisual playerVisual =
            InstantiateCharacter(canvas.transform, "Assets/Prefabs/UI/Greeting Etiquette Player.prefab");
        if (gentlemanVisual != null)
        {
            RectTransform gentleman = (RectTransform)gentlemanVisual.transform;
            SetRect(gentleman, new Vector2(0.169f, -0.00629f), new Vector2(0.781f, 0.81271f),
                new Vector2(77.4545f, 205.17f));
            // Match Damaso's visible idle height and keep the same floor line.
            gentleman.localScale = new Vector3(1.026738f, 1.026738f, 1f);
            gentleman.anchoredPosition = new Vector2(-198f, 55.181f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gentleman);
        }
        if (playerVisual != null)
        {
            RectTransform player = (RectTransform)playerVisual.transform;
            SetRect(player, new Vector2(0.27356f, -0.172724f), new Vector2(1.09289f, 0.912893f),
                new Vector2(739.13634f, 567.49111f));
            player.anchoredPosition = new Vector2(143f, -79f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
        }
        CreateArtwork(canvas.transform, "Parchment Controls Backing", Art(13),
            new Vector2(-0.012f, -0.24f), new Vector2(1.065f, 0.41f));
        Image speechBubble = CreateSpeechBubble(canvas.transform, bubbleFrames[0], Art(0),
            out Image speechCue, out TMP_Text speechCueLabel);

        GameObject controllerObject = new GameObject("Greeting Etiquette Minigame");
        SceneManager.MoveGameObjectToScene(controllerObject, scene);
        GreetingEtiquetteMinigame game = controllerObject.AddComponent<GreetingEtiquetteMinigame>();

        GameObject header = CreateLayoutObject(canvas.transform, "Greeting HUD");
        RectTransform headerRect = header.GetComponent<RectTransform>();
        SetRect(headerRect, new Vector2(0.34f, 0.978f),
            new Vector2(0.70f, 0.978f), new Vector2(0f, 185f));
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        ConfigureLayout<VerticalLayoutGroup>(header, 4f, expandWidth: true);
        TMP_Text title = CreateText(header.transform, "Title", "GREETING ETIQUETTE", 48, FontStyles.Bold);
        title.color = Cream;
        AddLayoutSize(title.gameObject, preferredHeight: 52f);

        GameObject progress = CreateLayoutObject(header.transform, "Progress Row");
        ConfigureLayout<HorizontalLayoutGroup>(progress, 12f, expandHeight: true);
        AddLayoutSize(progress, preferredHeight: 30f);
        TMP_Text roundText = CreateText(progress.transform, "Round Progress", "GREETING 1 / 5", 24, FontStyles.Bold);
        roundText.color = Cream;
        AddLayoutSize(roundText.gameObject, flexibleWidth: 1f);
        TMP_Text lengthText = CreateText(progress.transform, "Pattern Length", "3 KEY PATTERN", 20, FontStyles.Bold);
        lengthText.color = Cream;
        AddLayoutSize(lengthText.gameObject, flexibleWidth: 1f);

        TMP_Text instruction = CreateText(header.transform, "Instruction", "Watch the keys in the speech bubble", 27,
            FontStyles.Bold);
        AddLayoutSize(instruction.gameObject, preferredHeight: 36f);
        TMP_Text feedback = CreateText(header.transform, "Feedback", string.Empty, 22,
            FontStyles.Bold);
        AddLayoutSize(feedback.gameObject, preferredHeight: 27f);
        TMP_Text inputHint = CreateText(header.transform, "Input Hint",
            "Keyboard: Arrow Keys + Q / E    |    Touch: Tap the keys", 17, FontStyles.Normal);
        inputHint.color = Cream;
        AddLayoutSize(inputHint.gameObject, preferredHeight: 24f);

        GameObject keypadArea = CreateLayoutObject(canvas.transform, "Playable Controls");
        SetRect(keypadArea.GetComponent<RectTransform>(), new Vector2(0.752f, 0.03f),
            new Vector2(0.984f, 0.353f), Vector2.zero);

        GameObject keypad = new GameObject("Keypad", typeof(RectTransform), typeof(AspectRatioFitter));
        keypad.transform.SetParent(keypadArea.transform, false);
        SetRect(keypad.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero);
        AspectRatioFitter keypadFit = keypad.GetComponent<AspectRatioFitter>();
        keypadFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        keypadFit.aspectRatio = 1.26f;
        ConfigureLayout<VerticalLayoutGroup>(keypad, KeySpacing, expandWidth: true);

        Transform topRow = CreateKeyRow(keypad.transform, "Top Row");
        AddLayoutSize(CreateLayoutObject(topRow, "Left Space"), flexibleWidth: 1f);
        Image up = CreateInputButton(topRow, "Up Button", Art(0), game.PressUp);
        AddLayoutSize(CreateLayoutObject(topRow, "Right Space"), flexibleWidth: 1f);

        Transform middleRow = CreateKeyRow(keypad.transform, "Middle Row");
        Image left = CreateInputButton(middleRow, "Left Button", Art(5), game.PressLeft);
        Image down = CreateInputButton(middleRow, "Down Button", Art(6), game.PressDown);
        Image right = CreateInputButton(middleRow, "Right Button", Art(7), game.PressRight);

        Transform bottomRow = CreateKeyRow(keypad.transform, "Bottom Row");
        AddLayoutSize(CreateLayoutObject(bottomRow, "Left Space"), flexibleWidth: 0.5f);
        Image q = CreateInputButton(bottomRow, "Q Button", Art(9), game.PressQ, "Q");
        Image e = CreateInputButton(bottomRow, "E Button", Art(9), game.PressE, "E");
        AddLayoutSize(CreateLayoutObject(bottomRow, "Right Space"), flexibleWidth: 0.5f);

        GameObject resultPanel = CreateResultPanel(canvas.transform, game,
            out TMP_Text resultTitle, out TMP_Text resultBody);
        resultPanel.SetActive(false);

        SerializedObject serializedGame = new SerializedObject(game);
        Set(serializedGame, "successClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Success2.mp3"));
        Set(serializedGame, "failClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Minigames/Fail2.mp3"));
        Set(serializedGame, "speechBubble", speechBubble);
        Set(serializedGame, "speechCue", speechCue);
        Set(serializedGame, "speechCueLabel", speechCueLabel);
        SerializedProperty frames = serializedGame.FindProperty("speechBubbleFrames");
        frames.arraySize = bubbleFrames.Length;
        for (int i = 0; i < bubbleFrames.Length; i++)
            frames.GetArrayElementAtIndex(i).objectReferenceValue = bubbleFrames[i];
        Set(serializedGame, "upKey", up);
        Set(serializedGame, "downKey", down);
        Set(serializedGame, "leftKey", left);
        Set(serializedGame, "rightKey", right);
        Set(serializedGame, "qKey", q);
        Set(serializedGame, "eKey", e);
        Set(serializedGame, "titleText", title);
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

    private static Sprite FindSprite(Object[] assets, string spriteName)
    {
        Sprite sprite = System.Array.Find(assets, asset => asset is Sprite && asset.name == spriteName) as Sprite;
        if (sprite == null)
            throw new System.InvalidOperationException($"Could not load Greeting Etiquette sprite {spriteName}.");
        return sprite;
    }

    private static Image CreateSpeechBubble(Transform parent, Sprite bubbleSprite, Sprite previewKey,
        out Image cue, out TMP_Text cueLabel)
    {
        GameObject area = CreateLayoutObject(parent, "Speech Bubble Area");
        SetRect(area.GetComponent<RectTransform>(), new Vector2(0.052f, 0.564f),
            new Vector2(0.278f, 0.874f), Vector2.zero);
        Image bubble = CreateArtwork(area.transform, "Greeting Speech Bubble", bubbleSprite, Vector2.zero, Vector2.one);
        AspectRatioFitter fit = bubble.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = bubbleSprite.rect.width / bubbleSprite.rect.height;

        cue = CreateArtwork(bubble.transform, "Sequence Key", previewKey,
            new Vector2(0.25f, 0.395f), new Vector2(0.645f, 0.745f));
        cue.preserveAspect = true;
        cueLabel = CreateText(cue.transform, "Sequence Key Label", string.Empty, 58, FontStyles.Bold);
        cueLabel.color = Ink;
        FitLabel(cueLabel, 58f);
        cue.gameObject.SetActive(false);
        return bubble;
    }

    private static GameObject CreateResultPanel(
        Transform canvas,
        GreetingEtiquetteMinigame game,
        out TMP_Text resultTitle,
        out TMP_Text resultBody)
    {
        Color cardColor = new Color32(41, 42, 44, 255);
        Color cardOrange = new Color32(251, 176, 64, 255);
        GameObject overlay = CreatePanel(canvas, "Result Panel", new Color(0f, 0f, 0f, 0.58f),
            Vector2.zero, Vector2.one, Vector2.zero);
        GameObject card = CreatePanel(overlay.transform, "Result Card", cardColor,
            new Vector2(0.30f, 0.5f), new Vector2(0.70f, 0.5f), new Vector2(0f, 360f));
        ConfigureLayout<VerticalLayoutGroup>(card, 14f, new RectOffset(28, 28, 28, 28), expandWidth: true);
        resultTitle = CreateText(card.transform, "Result Title", "ETIQUETTE MASTERED", 42, FontStyles.Normal);
        resultTitle.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/MaragsaDisplay-GO6PD SDF.asset");
        resultTitle.color = cardOrange;
        FitLabel(resultTitle, 42f);
        AddLayoutSize(resultTitle.gameObject, preferredHeight: 54f);
        resultBody = CreateText(card.transform, "Result Body",
            "You remembered and returned all five greeting patterns.", 24, FontStyles.Normal);
        FitLabel(resultBody, 24f);
        AddLayoutSize(resultBody.gameObject, preferredHeight: 126f);
        GameObject actionRow = CreateLayoutObject(card.transform, "Result Action Row");
        ConfigureLayout<HorizontalLayoutGroup>(actionRow, 0f, expandHeight: true);
        AddLayoutSize(actionRow, preferredHeight: 60f);
        GameObject action = CreatePanel(actionRow.transform, "Primary Action Button", cardOrange,
            Vector2.zero, Vector2.one, Vector2.zero);
        Button playAgain = action.AddComponent<Button>();
        playAgain.targetGraphic = action.GetComponent<Image>();
        CreateText(action.transform, "Label", "START", 25, FontStyles.Bold).color = cardColor;
        AddLayoutSize(playAgain.gameObject, preferredWidth: 270f);
        UnityEventTools.AddPersistentListener(playAgain.onClick, game.RestartGame);
        return overlay;
    }

    private static Image CreateInputButton(
        Transform parent,
        string name,
        Sprite sprite,
        UnityEngine.Events.UnityAction action,
        string label = null)
    {
        Image key = CreateArtwork(parent, name, sprite, Vector2.zero, Vector2.zero);
        key.preserveAspect = true;
        key.raycastTarget = true;
        Button button = key.gameObject.AddComponent<Button>();
        button.targetGraphic = key;
        AddLayoutSize(button.gameObject, flexibleWidth: 1f);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        if (label != null)
        {
            TMP_Text keyLabel = CreateText(key.transform, "Label", label, 42, FontStyles.Bold);
            keyLabel.color = Ink;
            FitLabel(keyLabel, 42f);
        }
        return key;
    }

    private static void FitLabel(TMP_Text label, float maxSize)
    {
        label.fontSizeMin = 18f;
        label.fontSizeMax = maxSize;
        label.enableAutoSizing = true;
    }

    private static Image CreateArtwork(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject artwork = CreatePanel(parent, name, Color.white, anchorMin, anchorMax, Vector2.zero);
        Image image = artwork.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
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
        text.raycastTarget = false;
        SetRect(textObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero);
        return text;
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
