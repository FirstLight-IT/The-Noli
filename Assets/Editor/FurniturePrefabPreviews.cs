using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;

[InitializeOnLoad]
internal static class FurniturePrefabPreviews
{
    private const string FurnitureFolder = "Assets/Prefabs/Furniture";
    private const float GridLabelHeight = 14f;
    private static readonly Color DarkBackground = new Color32(80, 80, 80, 255);
    private static readonly Color LightBackground = new Color32(196, 196, 196, 255);
    private static readonly Dictionary<string, SpriteRenderer> Furniture = new();

    static FurniturePrefabPreviews()
    {
        EditorApplication.projectWindowItemOnGUI += DrawPreview;
        EditorApplication.projectChanged += RefreshFurniture;
        EditorApplication.delayCall += RefreshFurniture;
        PrefabStage.prefabStageOpened += OnPrefabStageOpened;
    }

    private static void OnPrefabStageOpened(PrefabStage stage)
    {
        if (!stage.assetPath.StartsWith(FurnitureFolder + "/", StringComparison.Ordinal))
            return;

        // Frame after Unity finishes applying its saved camera state for the stage.
        EditorApplication.delayCall += () => FrameFurniture(stage);
    }

    private static void FrameFurniture(PrefabStage stage)
    {
        var view = SceneView.lastActiveSceneView;
        if (PrefabStageUtility.GetCurrentPrefabStage() != stage || stage.prefabContentsRoot == null || view == null)
            return;

        Bounds bounds = default;
        bool hasBounds = false;
        foreach (Renderer renderer in stage.prefabContentsRoot.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || renderer.forceRenderingOff || renderer.bounds.size.sqrMagnitude == 0f)
                continue;
            if (!(renderer is SpriteRenderer { sprite: not null }) && !(renderer is SpriteShapeRenderer))
                continue;

            if (hasBounds)
                bounds.Encapsulate(renderer.bounds);
            else
                bounds = renderer.bounds;
            hasBounds = true;
        }

        if (hasBounds)
        {
            bounds.Expand(bounds.size * 0.15f);
            view.Frame(bounds, instant: true);
        }
    }

    private static void RefreshFurniture()
    {
        Furniture.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { FurnitureFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                continue;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // Furniture with child-only renderers, such as the chairs, keeps its native composite preview.
            if (prefab != null && prefab.TryGetComponent(out SpriteRenderer renderer))
                Furniture[guid] = renderer;
        }

        EditorApplication.RepaintProjectWindow();
    }

    private static void DrawPreview(string guid, Rect itemRect)
    {
        if (Event.current.type != EventType.Repaint || itemRect.height <= EditorGUIUtility.singleLineHeight ||
            !Furniture.TryGetValue(guid, out var renderer) || renderer == null || renderer.sprite == null)
            return;

        Sprite sprite = renderer.sprite;
        Texture2D texture = sprite.packed
            ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(sprite))
            : sprite.texture;
        if (texture == null)
            return;

        Rect pixels = sprite.packed ? sprite.rect : sprite.textureRect;
        if (pixels.width <= 0 || pixels.height <= 0)
            return;

        // The grid callback includes the label row. Leave it and its prefab icon visible.
        var tile = new Rect(itemRect.x + 1f, itemRect.y + 1f, itemRect.width - 2f, itemRect.height - GridLabelHeight - 2f);
        if (tile.width < 8f || tile.height < 8f)
            return;

        EditorGUI.DrawRect(tile, EditorGUIUtility.isProSkin ? DarkBackground : LightBackground);
        float padding = Mathf.Clamp(Mathf.Min(tile.width, tile.height) * 0.09f, 2f, 9f);
        float scale = Mathf.Min((tile.width - 2f * padding) / pixels.width, (tile.height - 2f * padding) / pixels.height);
        var size = pixels.size * scale;
        var drawRect = new Rect(tile.center - size * 0.5f, size);
        var uv = new Rect(
            (renderer.flipX ? pixels.xMax : pixels.xMin) / texture.width,
            (renderer.flipY ? pixels.yMax : pixels.yMin) / texture.height,
            (renderer.flipX ? -pixels.width : pixels.width) / texture.width,
            (renderer.flipY ? -pixels.height : pixels.height) / texture.height);

        Color previousColor = GUI.color;
        GUI.color = previousColor * renderer.color;
        GUI.DrawTextureWithTexCoords(drawRect, texture, uv);
        GUI.color = previousColor;
    }
}
