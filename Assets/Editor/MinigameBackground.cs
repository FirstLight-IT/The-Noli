using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class MinigameBackground
{
    private const string SpritePath = "Assets/Art/Minigames/Minigame-Background.png";

    public static void Apply(Image background)
    {
        background.raycastTarget = false;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (sprite == null)
        {
            Debug.LogWarning($"Could not load the shared minigame background at {SpritePath}.");
            return;
        }

        background.sprite = sprite;
        background.color = Color.white;

        AspectRatioFitter bounds = background.gameObject.AddComponent<AspectRatioFitter>();
        bounds.aspectRatio = sprite.rect.width / sprite.rect.height;
        bounds.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    }
}
