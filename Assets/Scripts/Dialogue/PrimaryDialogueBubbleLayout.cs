using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class PrimaryDialogueBubbleLayout : MonoBehaviour
{
    [SerializeField] private RectTransform portrait;
    [SerializeField] private RectTransform speechBubble;
    [SerializeField] private RectTransform closeButton;

    private RectTransform panel;

    private void OnEnable()
    {
        panel = (RectTransform)transform;
        FitBubble();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled)
            FitBubble();
    }

    private void FitBubble()
    {
        if (panel == null || portrait == null || speechBubble == null || closeButton == null)
            return;

        // The bubble's origin is at the tail tip, so fitting it keeps the tip by the portrait.
        float tailX = portrait.localPosition.x + speechBubble.localPosition.x;
        float availableWidth = panel.rect.xMax - tailX;
        float bubbleWidth = closeButton.localPosition.x + closeButton.rect.xMax;
        if (availableWidth <= 0f || bubbleWidth <= 0f)
            return;

        float scale = Mathf.Min(1f, availableWidth / bubbleWidth);
        speechBubble.localScale = new Vector3(scale, scale, 1f);
    }
}
