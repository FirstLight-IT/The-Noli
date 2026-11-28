using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

[RequireComponent(typeof(RectTransform))]
public sealed class MobileJoystick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField, InputControl(layout = "Vector2")]
    private string stickControlPath = "<Gamepad>/leftStick";
    [SerializeField, Min(1f)] private float movementRange = 96f;

    private RectTransform handle;
    private int? activePointerId;
    private Vector2 pressPosition;
    private Vector2 restPosition;

    protected override string controlPathInternal
    {
        get => stickControlPath;
        set => stickControlPath = value;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId.HasValue || eventData.button != PointerEventData.InputButton.Left)
            return;

        handle = (RectTransform)transform;
        if (!TryGetPointerPosition(eventData, out pressPosition))
            return;

        activePointerId = eventData.pointerId;
        restPosition = handle.anchoredPosition;
        SendValueToControl(Vector2.zero);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!OwnsPointer(eventData) || !TryGetPointerPosition(eventData, out Vector2 position))
            return;

        float range = Mathf.Max(1f, movementRange);
        Vector2 offset = Vector2.ClampMagnitude(position - pressPosition, range);
        handle.anchoredPosition = restPosition + offset;
        SendValueToControl(offset / range);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (OwnsPointer(eventData))
            CancelDrag();
    }

    internal void CancelDrag()
    {
        if (!activePointerId.HasValue)
            return;

        activePointerId = null;
        handle.anchoredPosition = restPosition;
        SendValueToControl(Vector2.zero);
    }

    protected override void OnDisable()
    {
        CancelDrag();
        base.OnDisable();
    }

    private bool OwnsPointer(PointerEventData eventData)
    {
        return activePointerId == eventData.pointerId &&
               eventData.button == PointerEventData.InputButton.Left;
    }

    private bool TryGetPointerPosition(PointerEventData eventData, out Vector2 position)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            handle.parent as RectTransform, eventData.position, eventData.pressEventCamera, out position);
    }
}
