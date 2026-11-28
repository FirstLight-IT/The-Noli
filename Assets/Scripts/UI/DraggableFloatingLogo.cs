using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class DraggableFloatingLogo : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Idle Float")]
    [SerializeField, Min(0f)] private float horizontalFloatDistance = 8f;
    [SerializeField, Min(0f)] private float verticalFloatDistance = 14f;
    [SerializeField, Min(0.01f)] private float floatSpeed = 0.85f;
    [SerializeField, Min(0f)] private float idleTiltDegrees = 1.25f;

    [Header("Drag Bounds")]
    [SerializeField, Range(0f, 1f)] private float rightSideStart = 0.5f;
    [SerializeField, Min(0f)] private float horizontalInset = 32f;
    [SerializeField, Min(0f)] private float verticalInset = 24f;

    private RectTransform logoRect;
    private RectTransform parentRect;
    private Canvas canvas;
    private Vector2 restingLocalPosition;
    private Vector2 pointerGrabOffset;
    private Quaternion restingRotation;
    private float floatPhase;
    private bool isDragging;
    private bool isInitialized;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        Initialize();
        restingLocalPosition = ClampToAllowedArea(restingLocalPosition);
        ApplyLocalPosition(restingLocalPosition);
    }

    private void LateUpdate()
    {
        if (!isInitialized || isDragging)
            return;

        floatPhase += Time.unscaledDeltaTime * floatSpeed;

        Vector2 floatOffset = new(
            Mathf.Sin(floatPhase * 0.77f) * horizontalFloatDistance,
            Mathf.Sin(floatPhase) * verticalFloatDistance);

        ApplyLocalPosition(ClampToAllowedArea(restingLocalPosition + floatOffset));
        logoRect.localRotation = restingRotation * Quaternion.Euler(
            0f,
            0f,
            Mathf.Sin(floatPhase * 0.55f) * idleTiltDegrees);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        Initialize();
        if (!isInitialized)
            return;

        isDragging = true;
        logoRect.localRotation = restingRotation;

        if (TryGetPointerLocalPosition(eventData, out Vector2 pointerLocalPosition))
            pointerGrabOffset = (Vector2)logoRect.localPosition - pointerLocalPosition;
        else
            pointerGrabOffset = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !TryGetPointerLocalPosition(eventData, out Vector2 pointerLocalPosition))
            return;

        restingLocalPosition = ClampToAllowedArea(pointerLocalPosition + pointerGrabOffset);
        ApplyLocalPosition(restingLocalPosition);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        OnDrag(eventData);
        isDragging = false;
        restingLocalPosition = ClampToAllowedArea(logoRect.localPosition);
        floatPhase = 0f;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!isInitialized || isDragging)
            return;

        restingLocalPosition = ClampToAllowedArea(restingLocalPosition);
    }

    private void Initialize()
    {
        if (isInitialized)
            return;

        logoRect = transform as RectTransform;
        parentRect = logoRect != null ? logoRect.parent as RectTransform : null;
        canvas = GetComponentInParent<Canvas>();

        if (logoRect == null || parentRect == null || canvas == null)
        {
            Debug.LogWarning("DraggableFloatingLogo requires a RectTransform under a Canvas.", this);
            enabled = false;
            return;
        }

        restingLocalPosition = logoRect.localPosition;
        restingRotation = logoRect.localRotation;
        isInitialized = true;
    }

    private bool TryGetPointerLocalPosition(PointerEventData eventData, out Vector2 pointerLocalPosition)
    {
        Camera eventCamera = eventData.pressEventCamera;
        if (eventCamera == null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            eventCamera = canvas.worldCamera;

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            eventData.position,
            eventCamera,
            out pointerLocalPosition);
    }

    private Vector2 ClampToAllowedArea(Vector2 localPosition)
    {
        Rect bounds = parentRect.rect;
        float minX = Mathf.Lerp(bounds.xMin, bounds.xMax, rightSideStart) + horizontalInset;
        float maxX = bounds.xMax - horizontalInset;
        float minY = bounds.yMin + verticalInset;
        float maxY = bounds.yMax - verticalInset;

        if (minX > maxX)
            minX = maxX = (bounds.xMin + bounds.xMax) * 0.5f;
        if (minY > maxY)
            minY = maxY = (bounds.yMin + bounds.yMax) * 0.5f;

        return new Vector2(
            Mathf.Clamp(localPosition.x, minX, maxX),
            Mathf.Clamp(localPosition.y, minY, maxY));
    }

    private void ApplyLocalPosition(Vector2 localPosition)
    {
        Vector3 position = logoRect.localPosition;
        position.x = localPosition.x;
        position.y = localPosition.y;
        logoRect.localPosition = position;
    }
}
