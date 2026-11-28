using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Adds subtle scale feedback to a UI control without changing its layout size.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Selectable))]
public sealed class UIButtonScaleFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField, Min(1f)] private float hoverScale = 1.025f;
    [SerializeField, Min(1f)] private float pressedScale = 1.04f;
    [SerializeField, Min(0.01f)] private float transitionDuration = 0.08f;

    private Selectable selectable;
    private Vector3 baseScale;
    private Coroutine scaleRoutine;
    private bool isHovering;
    private bool isPressed;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        isHovering = false;
        isPressed = false;

        if (baseScale != Vector3.zero)
            transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        isHovering = false;
        isPressed = false;

        if (baseScale != Vector3.zero)
            transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        AnimateToCurrentState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        isPressed = false;
        AnimateToCurrentState();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !CanInteract())
            return;

        isPressed = true;
        AnimateToCurrentState();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        isPressed = false;
        AnimateToCurrentState();
    }

    private bool CanInteract()
    {
        return selectable != null && selectable.IsInteractable();
    }

    private void AnimateToCurrentState()
    {
        float multiplier = 1f;
        if (CanInteract())
            multiplier = isPressed ? pressedScale : isHovering ? hoverScale : 1f;

        Vector3 targetScale = baseScale * multiplier;
        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);

        scaleRoutine = StartCoroutine(AnimateScale(targetScale));
    }

    private IEnumerator AnimateScale(Vector3 targetScale)
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            t = t * t * (3f - 2f * t);
            transform.localScale = Vector3.LerpUnclamped(startScale, targetScale, t);
            yield return null;
        }

        transform.localScale = targetScale;
        scaleRoutine = null;
    }
}
