using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class MobileController : MonoBehaviour
{
    private static readonly Color JoystickBackgroundColor =
        new(0.035f, 0.055f, 0.075f, 0.72f);
    private static readonly Color JoystickHandleColor =
        new(0.91f, 0.72f, 0.34f, 0.96f);
    private static readonly Color PrimaryButtonColor =
        new(0.56f, 0.16f, 0.12f, 0.94f);
    private static readonly Color SecondaryButtonColor =
        new(0.12f, 0.23f, 0.30f, 0.94f);
    private static readonly Color LabelColor =
        new(1f, 0.94f, 0.78f, 1f);

    [Header("Availability")]
    [SerializeField] private bool showInEditor = true;
    [SerializeField, Range(30, 120)] private int targetFrameRate = 60;

    [Header("Layout")]
    [SerializeField, Min(0f)] private float edgePadding = 32f;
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
        ConfigurePresentation();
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
    }

    private void ResolveControls()
    {
        joystickBackground = FindRectTransform("Joystick Background");
        joystickHandle = FindRectTransform("Joystick Handle");
        if (joystickHandle != null)
            joystickHandle.TryGetComponent(out joystick);
        primaryButton = FindRectTransform("A Button");
        secondaryButton = FindRectTransform("B Button");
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

    private void ConfigurePresentation()
    {
        ConfigureGraphic(joystickBackground, JoystickBackgroundColor);
        ConfigureGraphic(joystickHandle, JoystickHandleColor);
        ConfigureActionButton(primaryButton, PrimaryButtonColor, "A", "INTERACT");
        ConfigureActionButton(secondaryButton, SecondaryButtonColor, "B", "JOURNAL");
    }

    private static void ConfigureGraphic(RectTransform target, Color color)
    {
        if (target == null || !target.TryGetComponent(out Image image))
            return;

        image.color = color;
        image.preserveAspect = true;
    }

    private static void ConfigureActionButton(
        RectTransform target,
        Color normalColor,
        string buttonName,
        string actionName)
    {
        if (target == null)
            return;

        if (target.TryGetComponent(out Image image))
        {
            image.color = normalColor;
            image.preserveAspect = true;
        }

        if (target.TryGetComponent(out Button button))
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        TMP_Text label = target.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
            return;

        label.text = $"<size=46><b>{buttonName}</b></size>\n<size=17>{actionName}</size>";
        label.color = LabelColor;
        label.fontStyle = FontStyles.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.lineSpacing = -32f;
        label.raycastTarget = false;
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
        float safeLeft = safeArea.xMin * unitsPerPixelX;
        float safeRight = (Screen.width - safeArea.xMax) * unitsPerPixelX;
        float safeBottom = safeArea.yMin * unitsPerPixelY;

        if (joystick != null)
            joystick.CancelDrag();

        SetBottomLeft(
            joystickBackground,
            joystickSize,
            new Vector2(
                safeLeft + edgePadding + joystickSize.x * 0.5f,
                safeBottom + edgePadding + joystickSize.y * 0.5f));
        SetBottomLeft(
            joystickHandle,
            joystickHandleSize,
            new Vector2(
                safeLeft + edgePadding + joystickSize.x * 0.5f,
                safeBottom + edgePadding + joystickSize.y * 0.5f));

        SetBottomRight(
            primaryButton,
            primaryButtonSize,
            new Vector2(
                -(safeRight + edgePadding + primaryButtonSize.x * 0.5f),
                safeBottom + edgePadding + primaryButtonSize.y * 0.5f));
        SetBottomRight(
            secondaryButton,
            secondaryButtonSize,
            new Vector2(
                -(safeRight + edgePadding + primaryButtonSize.x + 20f +
                  secondaryButtonSize.x * 0.5f),
                safeBottom + edgePadding + secondaryButtonSize.y * 0.5f - 18f));

        lastSafeArea = safeArea;
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
    }

    private static void SetBottomLeft(
        RectTransform target,
        Vector2 size,
        Vector2 position)
    {
        if (target == null)
            return;

        target.anchorMin = Vector2.zero;
        target.anchorMax = Vector2.zero;
        target.pivot = new Vector2(0.5f, 0.5f);
        target.sizeDelta = size;
        target.anchoredPosition = position;
    }

    private static void SetBottomRight(
        RectTransform target,
        Vector2 size,
        Vector2 position)
    {
        if (target == null)
            return;

        target.anchorMin = Vector2.right;
        target.anchorMax = Vector2.right;
        target.pivot = new Vector2(0.5f, 0.5f);
        target.sizeDelta = size;
        target.anchoredPosition = position;
    }
}
