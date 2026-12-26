#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AudioSettingsSceneInstaller
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string MansionScenePath = "Assets/Scenes/Mansion.unity";
    private const string MusicPath =
        "Assets/Audio/Music/Savfk - The Invention Rooms.mp3";

    [MenuItem("The Noli/Audio/Install Audio Settings")]
    public static void InstallAll()
    {
        InstallMainMenu();
        InstallPauseMenu();
        AssetDatabase.SaveAssets();
        Debug.Log("Installed Music and SFX settings in MainMenu and Mansion.");
    }

    [MenuItem("The Noli/Audio/Install Main Menu Settings")]
    public static void InstallMainMenuOnly()
    {
        InstallMainMenu();
        AssetDatabase.SaveAssets();
        Debug.Log("Installed consolidated Settings in MainMenu.");
    }

    private static void InstallMainMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        GameObject controllerObject = FindInScene(scene, "Main Menu Controller");
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        Button templateButton = FindInScene(scene, "Account Button").GetComponent<Button>();
        TMP_Dropdown languageSource =
            FindInScene(scene, "Language Dropdown").GetComponent<TMP_Dropdown>();
        TMP_Dropdown languageTemplate = Object.Instantiate(languageSource);
        languageTemplate.gameObject.name = "Language Template (Temporary)";
        languageTemplate.gameObject.SetActive(false);

        Transform menuParent = FindInScene(scene, "Buttons").transform;
        GameObject existingSettingsButton = TryFindInScene(scene, "Settings Button");
        RectTransform menuSlotRect = existingSettingsButton != null
            ? (RectTransform)existingSettingsButton.transform
            : (RectTransform)languageSource.transform;
        Vector2 slotAnchorMin = menuSlotRect.anchorMin;
        Vector2 slotAnchorMax = menuSlotRect.anchorMax;
        Vector2 slotPivot = menuSlotRect.pivot;
        Vector2 slotPosition = menuSlotRect.anchoredPosition;
        Vector2 slotSize = menuSlotRect.sizeDelta;
        Quaternion slotRotation = menuSlotRect.localRotation;
        Vector3 slotScale = menuSlotRect.localScale;
        int menuSiblingIndex = existingSettingsButton != null
            ? existingSettingsButton.transform.GetSiblingIndex()
            : languageSource.transform.GetSiblingIndex();

        RemoveIfPresent(scene, "Audio Settings Button");
        RemoveIfPresent(scene, "Settings Button");
        RemoveIfPresent(scene, "Audio Settings Overlay");
        RemoveIfPresent(scene, "Settings Overlay");
        RemoveIfPresent(scene, "Main Menu Music");
        RemoveAudioSettingsController(controllerObject);

        Button openButton = CloneButton(
            templateButton,
            menuParent,
            "Settings Button",
            "Settings");
        RectTransform openRect = (RectTransform)openButton.transform;
        ApplyRectLayout(
            openRect,
            slotAnchorMin,
            slotAnchorMax,
            slotPivot,
            slotPosition,
            slotSize,
            slotRotation,
            slotScale);
        openRect.SetSiblingIndex(menuSiblingIndex);

        AudioSettingsPanelController panel = CreateSettingsPanel(
            controllerObject,
            canvas.transform,
            openButton,
            templateButton,
            "Settings Overlay",
            AudioSettingsScope.MainMenu,
            languageTemplate);

        if (languageSource != null)
            Object.DestroyImmediate(languageSource.gameObject);
        Object.DestroyImmediate(languageTemplate.gameObject);

        GameObject musicObject = new("Main Menu Music");
        musicObject.transform.SetParent(controllerObject.transform, false);
        AudioSource source = musicObject.AddComponent<AudioSource>();
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.volume = 1f;
        AudioVolumeSource volumeSource = musicObject.AddComponent<AudioVolumeSource>();
        SerializedObject volumeSerialized = new(volumeSource);
        volumeSerialized.FindProperty("scope").enumValueIndex =
            (int)AudioSettingsScope.MainMenu;
        volumeSerialized.FindProperty("channel").enumValueIndex =
            (int)GameAudioChannel.Music;
        volumeSerialized.FindProperty("baseVolume").floatValue = 0.75f;
        volumeSerialized.FindProperty("startupFadeDuration").floatValue = 0.4f;
        volumeSerialized.FindProperty("startupTime").floatValue = 1.9f;
        volumeSerialized.ApplyModifiedPropertiesWithoutUndo();

        panel.Close();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void InstallPauseMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(MansionScenePath, OpenSceneMode.Single);
        PauseMenuController pauseController =
            FindInScene(scene, "Pause Controller").GetComponent<PauseMenuController>();
        Transform pausePage = FindInScene(scene, "Pause Page").transform;
        Transform panelParent = FindInScene(scene, "Pause Menu Panel").transform;
        Button templateButton = FindInScene(scene, "Resume Button").GetComponent<Button>();

        RemoveIfPresent(scene, "Audio Settings Button");
        RemoveIfPresent(scene, "Audio Settings Overlay");
        RemoveAudioSettingsController(pauseController.gameObject);

        Button openButton = CloneButton(
            templateButton,
            pausePage,
            "Audio Settings Button",
            "Audio Settings");
        RectTransform resumeRect = (RectTransform)templateButton.transform;
        RectTransform openRect = (RectTransform)openButton.transform;
        openRect.anchoredPosition = resumeRect.anchoredPosition + new Vector2(310f, 0f);
        openRect.sizeDelta = new Vector2(250f, resumeRect.sizeDelta.y);

        AudioSettingsPanelController panel = CreateSettingsPanel(
            pauseController.gameObject,
            panelParent,
            openButton,
            templateButton,
            "Audio Settings Overlay",
            AudioSettingsScope.Gameplay,
            null);

        SerializedObject pauseSerialized = new(pauseController);
        pauseSerialized.FindProperty("audioSettingsPanel").objectReferenceValue = panel;
        pauseSerialized.ApplyModifiedPropertiesWithoutUndo();
        panel.Close();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static AudioSettingsPanelController CreateSettingsPanel(
        GameObject controllerOwner,
        Transform parent,
        Button openButton,
        Button templateButton,
        string overlayName,
        AudioSettingsScope scope,
        TMP_Dropdown languageTemplate)
    {
        TMP_Text textTemplate = templateButton.GetComponentInChildren<TMP_Text>(true);

        GameObject overlay = CreateUiObject(overlayName, parent);
        Stretch((RectTransform)overlay.transform);
        Image shade = overlay.AddComponent<Image>();
        shade.color = new Color(0.025f, 0.02f, 0.015f, 0.93f);

        GameObject card = CreateUiObject(
            scope == AudioSettingsScope.MainMenu ? "Settings Card" : "Audio Settings Card",
            overlay.transform);
        RectTransform cardRect = (RectTransform)card.transform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = scope == AudioSettingsScope.MainMenu
            ? new Vector2(820f, 680f)
            : new Vector2(820f, 540f);
        cardRect.anchoredPosition = Vector2.zero;
        Image cardImage = card.AddComponent<Image>();
        cardImage.color = new Color(0.22f, 0.15f, 0.09f, 1f);

        TMP_Text title = CreateText(
            "Title",
            card.transform,
            textTemplate,
            scope == AudioSettingsScope.MainMenu ? "Settings" : "Audio Settings",
            48f,
            TextAlignmentOptions.Center);
        float titleY = scope == AudioSettingsScope.MainMenu ? 260f : 190f;
        float musicY = scope == AudioSettingsScope.MainMenu ? 140f : 75f;
        float sfxY = scope == AudioSettingsScope.MainMenu ? 30f : -35f;
        float backY = scope == AudioSettingsScope.MainMenu ? -245f : -185f;
        SetRect(title.rectTransform, new Vector2(0f, titleY), new Vector2(720f, 70f));

        TMP_Text musicLabel = CreateText(
            "Music Label",
            card.transform,
            textTemplate,
            "Music",
            34f,
            TextAlignmentOptions.Left);
        SetRect(musicLabel.rectTransform, new Vector2(-260f, musicY), new Vector2(180f, 55f));

        Slider musicSlider = CreateSlider("Music Slider", card.transform);
        SetRect((RectTransform)musicSlider.transform, new Vector2(25f, musicY), new Vector2(390f, 42f));

        TMP_Text musicValue = CreateText(
            "Music Value",
            card.transform,
            textTemplate,
            "80%",
            30f,
            TextAlignmentOptions.Center);
        SetRect(musicValue.rectTransform, new Vector2(305f, musicY), new Vector2(120f, 55f));

        TMP_Text sfxLabel = CreateText(
            "SFX Label",
            card.transform,
            textTemplate,
            "SFX",
            34f,
            TextAlignmentOptions.Left);
        SetRect(sfxLabel.rectTransform, new Vector2(-260f, sfxY), new Vector2(180f, 55f));

        Slider sfxSlider = CreateSlider("SFX Slider", card.transform);
        SetRect((RectTransform)sfxSlider.transform, new Vector2(25f, sfxY), new Vector2(390f, 42f));

        TMP_Text sfxValue = CreateText(
            "SFX Value",
            card.transform,
            textTemplate,
            "100%",
            30f,
            TextAlignmentOptions.Center);
        SetRect(sfxValue.rectTransform, new Vector2(305f, sfxY), new Vector2(120f, 55f));

        TMP_Dropdown languageDropdown = null;
        if (scope == AudioSettingsScope.MainMenu && languageTemplate != null)
        {
            TMP_Text languageLabel = CreateText(
                "Language Label",
                card.transform,
                textTemplate,
                "Language",
                34f,
                TextAlignmentOptions.Left);
            SetRect(languageLabel.rectTransform, new Vector2(-260f, -80f), new Vector2(180f, 55f));

            GameObject languageObject =
                Object.Instantiate(languageTemplate.gameObject, card.transform, false);
            languageObject.name = "Language Dropdown";
            languageObject.SetActive(true);
            languageDropdown = languageObject.GetComponent<TMP_Dropdown>();
            SetRect((RectTransform)languageObject.transform, new Vector2(80f, -80f), new Vector2(500f, 82f));
        }

        Button closeButton = CloneButton(
            templateButton,
            card.transform,
            scope == AudioSettingsScope.MainMenu ? "Settings Back Button" : "Audio Settings Back Button",
            "Back");
        SetRect((RectTransform)closeButton.transform, new Vector2(0f, backY), new Vector2(260f, 72f));

        AudioSettingsPanelController controller =
            controllerOwner.AddComponent<AudioSettingsPanelController>();
        SerializedObject serialized = new(controller);
        serialized.FindProperty("scope").enumValueIndex = (int)scope;
        serialized.FindProperty("panelRoot").objectReferenceValue = overlay;
        serialized.FindProperty("openButton").objectReferenceValue = openButton;
        serialized.FindProperty("closeButton").objectReferenceValue = closeButton;
        serialized.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        serialized.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        serialized.FindProperty("musicValueText").objectReferenceValue = musicValue;
        serialized.FindProperty("sfxValueText").objectReferenceValue = sfxValue;
        serialized.FindProperty("languageDropdown").objectReferenceValue = languageDropdown;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        overlay.SetActive(false);
        return controller;
    }

    private static void RemoveAudioSettingsController(GameObject owner)
    {
        AudioSettingsPanelController existing =
            owner.GetComponent<AudioSettingsPanelController>();
        if (existing != null)
            Object.DestroyImmediate(existing);
    }

    private static Slider CreateSlider(string name, Transform parent)
    {
        GameObject root = CreateUiObject(name, parent);
        Slider slider = root.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        GameObject background = CreateUiObject("Background", root.transform);
        Stretch((RectTransform)background.transform, 0f, 13f);
        Image backgroundImage = background.AddComponent<Image>();
        backgroundImage.color = new Color(0.08f, 0.055f, 0.035f, 1f);

        GameObject fillArea = CreateUiObject("Fill Area", root.transform);
        Stretch((RectTransform)fillArea.transform, 14f, 14f);
        GameObject fill = CreateUiObject("Fill", fillArea.transform);
        Stretch((RectTransform)fill.transform);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.86f, 0.59f, 0.25f, 1f);

        GameObject handleArea = CreateUiObject("Handle Slide Area", root.transform);
        Stretch((RectTransform)handleArea.transform, 14f, 0f);
        GameObject handle = CreateUiObject("Handle", handleArea.transform);
        RectTransform handleRect = (RectTransform)handle.transform;
        handleRect.sizeDelta = new Vector2(32f, 48f);
        Image handleImage = handle.AddComponent<Image>();
        handleImage.color = new Color(1f, 0.87f, 0.62f, 1f);

        slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    private static Button CloneButton(
        Button template,
        Transform parent,
        string name,
        string label)
    {
        GameObject clone = Object.Instantiate(template.gameObject, parent, false);
        clone.name = name;
        Button button = clone.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        TMP_Text text = clone.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.SetText(label);
        return button;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        TMP_Text template,
        string value,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = CreateUiObject(name, parent);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
        }

        text.color = new Color(1f, 0.87f, 0.62f, 1f);
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject gameObject = new(name, typeof(RectTransform));
        gameObject.layer = 5;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void Stretch(RectTransform rect, float horizontalInset = 0f, float verticalInset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalInset, verticalInset);
        rect.offsetMax = new Vector2(-horizontalInset, -verticalInset);
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void ApplyRectLayout(
        RectTransform destination,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 position,
        Vector2 size,
        Quaternion rotation,
        Vector3 scale)
    {
        destination.anchorMin = anchorMin;
        destination.anchorMax = anchorMax;
        destination.pivot = pivot;
        destination.anchoredPosition = position;
        destination.sizeDelta = size;
        destination.localRotation = rotation;
        destination.localScale = scale;
    }

    private static GameObject FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, name);
            if (found != null)
                return found.gameObject;
        }

        throw new MissingReferenceException($"Could not find '{name}' in {scene.path}.");
    }

    private static GameObject TryFindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, name);
            if (found != null)
                return found.gameObject;
        }

        return null;
    }

    private static Transform FindRecursive(Transform parent, string name)
    {
        if (parent.name == name)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindRecursive(parent.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }

    private static void RemoveIfPresent(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, name);
            if (found == null)
                continue;

            Object.DestroyImmediate(found.gameObject);
            return;
        }
    }
}
#endif
