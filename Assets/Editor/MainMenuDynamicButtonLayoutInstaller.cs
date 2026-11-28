using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuDynamicButtonLayoutInstaller
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    private static readonly string[] ButtonOrder =
    {
        "New Game Button",
        "Load Game Button",
        "Settings Button",
        "Account Button",
        "Classrooms Button"
    };

    [MenuItem("The Noli/Apply Main Menu Dynamic Button Layout")]
    public static void ApplyLayout()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ClassroomMenuController classroomMenu = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<ClassroomMenuController>(true))
            .SingleOrDefault();
        if (classroomMenu == null)
            throw new InvalidOperationException(
                "MainMenu requires exactly one ClassroomMenuController.");

        RectTransform buttonsRoot = classroomMenu.GetComponent<RectTransform>();
        if (buttonsRoot == null || buttonsRoot.name != "Buttons")
            throw new InvalidOperationException(
                "ClassroomMenuController must remain on the Main Menu Buttons container.");

        VerticalLayoutGroup layout = GetOrAdd<VerticalLayoutGroup>(buttonsRoot.gameObject);
        layout.padding = new RectOffset(200, 0, 0, 0);
        layout.spacing = 60f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.reverseArrangement = false;

        Dictionary<string, RectTransform> buttons = buttonsRoot
            .Cast<Transform>()
            .OfType<RectTransform>()
            .Where(child => ButtonOrder.Contains(child.name))
            .ToDictionary(child => child.name);

        for (int index = 0; index < ButtonOrder.Length; index++)
        {
            string buttonName = ButtonOrder[index];
            if (!buttons.TryGetValue(buttonName, out RectTransform button))
                throw new InvalidOperationException(
                    $"Main Menu Buttons is missing {buttonName}.");

            button.SetSiblingIndex(index);
            button.anchorMin = new Vector2(0.5f, 0.5f);
            button.anchorMax = new Vector2(0.5f, 0.5f);
            button.pivot = new Vector2(0.5f, 0.5f);
            button.localScale = Vector3.one;

            LayoutElement element = GetOrAdd<LayoutElement>(button.gameObject);
            element.ignoreLayout = false;
            element.minWidth = -1f;
            element.minHeight = -1f;
            element.preferredWidth = 500f;
            element.preferredHeight = 100f;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(buttonsRoot);
        Validate(buttonsRoot, layout);

        EditorUtility.SetDirty(layout);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log(
            "Applied the dynamic, middle-aligned Main Menu button layout. " +
            "Hidden role-specific buttons are excluded automatically.");
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void Validate(
        RectTransform buttonsRoot,
        VerticalLayoutGroup layout)
    {
        if (layout.childAlignment != TextAnchor.MiddleCenter ||
            !layout.childControlWidth ||
            !layout.childControlHeight ||
            layout.childForceExpandWidth ||
            layout.childForceExpandHeight)
        {
            throw new InvalidOperationException(
                "Main Menu button layout is not configured for centered fixed-size buttons.");
        }

        for (int index = 0; index < ButtonOrder.Length; index++)
        {
            Transform child = buttonsRoot.GetChild(index);
            if (child.name != ButtonOrder[index])
                throw new InvalidOperationException(
                    "Main Menu button sibling order does not match the visual order.");

            LayoutElement element = child.GetComponent<LayoutElement>();
            if (element == null || element.ignoreLayout ||
                !Mathf.Approximately(element.preferredWidth, 500f) ||
                !Mathf.Approximately(element.preferredHeight, 100f))
            {
                throw new InvalidOperationException(
                    $"{child.name} is missing its fixed button layout element.");
            }
        }
    }
}
