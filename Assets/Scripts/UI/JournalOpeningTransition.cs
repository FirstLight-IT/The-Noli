using UnityEngine;

public sealed class JournalOpeningTransition : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField, Min(0f)] private float duration = 0.32f;

    private Vector2 restingPosition;
    private Vector2 openingOffset;
    private float elapsed;
    private bool isOpening;

    private void OnEnable()
    {
        if (content == null || duration <= 0f)
            return;

        restingPosition = content.anchoredPosition;
        openingOffset = Vector2.down * content.rect.height;
        elapsed = 0f;
        isOpening = true;
        ApplyProgress(0f);
    }

    private void Update()
    {
        if (!isOpening)
            return;

        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        ApplyProgress(progress);
        isOpening = progress < 1f;
    }

    private void OnDisable()
    {
        if (!isOpening)
            return;

        ApplyProgress(1f);
        isOpening = false;
    }

    private void ApplyProgress(float progress)
    {
        float remaining = 1f - progress;
        content.anchoredPosition = restingPosition + openingOffset * (remaining * remaining * remaining);
    }
}
