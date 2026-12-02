using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class MobileController : MonoBehaviour
{
    [Header("Availability")]
    [SerializeField] private bool showInEditor = true;
    [SerializeField, Range(30, 120)] private int targetFrameRate = 60;

    [Header("Layout")]
    [SerializeField] private Vector2 joystickSize = new(276f, 276f);
    [SerializeField] private Vector2 joystickHandleSize = new(116f, 116f);
    [SerializeField] private Vector2 primaryButtonSize = new(172f, 172f);
    [SerializeField] private Vector2 secondaryButtonSize = new(142f, 142f);

    private Canvas controlsCanvas;
    private RectTransform canvasRect;
    private RectTransform joystickBackground;
    private RectTransform joystickHandle;
    private MobileJoystick joystick;
    private RectTransform primaryButton;
    private RectTransform secondaryButton;
    private Vector2 joystickBackgroundPosition;
    private Vector2 joystickHandlePosition;
    private Vector2 primaryButtonPosition;
    private Vector2 secondaryButtonPosition;
    private Rect lastSafeArea;
    private int lastScreenWidth;
    private int lastScreenHeight;

    private void Awake()
    {
        bool shouldShow = Application.isMobilePlatform;
#if UNITY_EDITOR
        shouldShow |= showInEditor;
#endif
        if (!shouldShow)
        {
            gameObject.SetActive(false);
            return;
        }

        Application.targetFrameRate = targetFrameRate;
        controlsCanvas = GetComponent<Canvas>();
        canvasRect = transform as RectTransform;
        ResolveControls();
        ApplySafeAreaLayout(force: true);
    }

    private void Start()
    {
        // Canvas dimensions are final after the first layout pass.
        ApplySafeAreaLayout(force: true);
    }

    private void LateUpdate()
    {
        ApplySafeAreaLayout(force: false);
        UpdateJoystickVisibility();
    }

    private void UpdateJoystickVisibility()
    {
        bool visible = !InventoryController.IsJournalOpen && !MissionController.IsAnyDialogueActive();
        if (joystickBackground != null && joystickBackground.gameObject.activeSelf != visible)
            joystickBackground.gameObject.SetActive(visible);
        if (joystickHandle != null && joystickHandle.gameObject.activeSelf != visible)
            joystickHandle.gameObject.SetActive(visible);
    }

    private void ResolveControls()
    {
        joystickBackground = FindRectTransform("Joystick Background");
        joystickHandle = FindRectTransform("Joystick Handle");
        if (joystickHandle != null)
            joystickHandle.TryGetComponent(out joystick);
        primaryButton = FindRectTransform("A Button");
        secondaryButton = FindRectTransform("B Button");

        // Use the scene layout as the baseline for every safe-area update.
        joystickBackgroundPosition = joystickBackground?.anchoredPosition ?? Vector2.zero;
        joystickHandlePosition = joystickHandle?.anchoredPosition ?? Vector2.zero;
        primaryButtonPosition = primaryButton?.anchoredPosition ?? Vector2.zero;
        secondaryButtonPosition = secondaryButton?.anchoredPosition ?? Vector2.zero;
    }

    private RectTransform FindRectTransform(string objectName)
    {
        RectTransform[] descendants = GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform descendant in descendants)
        {
            if (descendant.name == objectName)
                return descendant;
        }

        Debug.LogError($"Mobile control '{objectName}' is missing.", this);
        return null;
    }

    private void ApplySafeAreaLayout(bool force)
    {
        if (canvasRect == null || controlsCanvas == null)
            return;

        Rect safeArea = Screen.safeArea;
        if (!force && safeArea == lastSafeArea &&
            Screen.width == lastScreenWidth && Screen.height == lastScreenHeight)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        Rect canvasBounds = canvasRect.rect;
        if (canvasBounds.width <= 0f || canvasBounds.height <= 0f ||
            Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        float unitsPerPixelX = canvasBounds.width / Screen.width;
        float unitsPerPixelY = canvasBounds.height / Screen.height;
        Vector2 bottomLeftInset = new(safeArea.xMin * unitsPerPixelX, safeArea.yMin * unitsPerPixelY);
        Vector2 topRightInset = new(
            (Screen.width - safeArea.xMax) * unitsPerPixelX,
            (Screen.height - safeArea.yMax) * unitsPerPixelY);

        if (joystick != null)
            joystick.CancelDrag();

        ApplySafeArea(joystickBackground, joystickSize, joystickBackgroundPosition, bottomLeftInset, topRightInset);
        ApplySafeArea(joystickHandle, joystickHandleSize, joystickHandlePosition, bottomLeftInset, topRightInset);
        ApplySafeArea(primaryButton, primaryButtonSize, primaryButtonPosition, bottomLeftInset, topRightInset);
        ApplySafeArea(secondaryButton, secondaryButtonSize, secondaryButtonPosition, bottomLeftInset, topRightInset);

        lastSafeArea = safeArea;
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
    }

    private static void ApplySafeArea(
        RectTransform target,
        Vector2 size,
        Vector2 scenePosition,
        Vector2 bottomLeftInset,
        Vector2 topRightInset)
    {
        if (target == null)
            return;

        Vector2 anchorMin = target.anchorMin;
        Vector2 anchorMax = target.anchorMax;
        Vector2 pivot = target.pivot;
        float anchorX = Mathf.Lerp(anchorMin.x, anchorMax.x, pivot.x);
        float anchorY = Mathf.Lerp(anchorMin.y, anchorMax.y, pivot.y);
        Vector2 safeOffset = new(
            Mathf.Lerp(bottomLeftInset.x, -topRightInset.x, anchorX),
            Mathf.Lerp(bottomLeftInset.y, -topRightInset.y, anchorY));
        target.sizeDelta = size;
        target.anchoredPosition = scenePosition + safeOffset;
    }
}
