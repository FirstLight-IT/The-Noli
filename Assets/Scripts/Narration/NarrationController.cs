using System.Collections;
using TMPro;
using UnityEngine;

public class NarrationController : MonoBehaviour
{
    public static NarrationController Instance { get; private set; }
    public bool IsNarrationActive { get; private set; }

    [Header("Narration UI")]
    [SerializeField] private GameObject narrationPanel;
    [SerializeField] private TMP_Text narrationText;
    [SerializeField] private TMP_Text headingText;
    [SerializeField] private GameObject closeButton;

    [Header("Panel Animation")]
    [SerializeField] private RectTransform layout;
    [SerializeField] private RectTransform bookmark;
    [SerializeField] private RectTransform headingBox;
    [SerializeField] private RectTransform bodyBox;

    [Header("Opening Sequence")]
    [SerializeField] private bool playOpeningOnStart = true;
    [SerializeField] private NarrationSequenceSO openingSequence;
    [SerializeField] private string missionToStartAfterOpening;

    [Header("Text")]
    [SerializeField, Min(0f)] private float secondsPerCharacter = 0.025f;

    private const float BookmarkDuration = 0.54f;
    private const float HeadingStart = 0.47f;
    private const float HeadingDuration = 0.41f;
    private const float BodyStart = 0.64f;
    private const float BodyDuration = 0.50f;
    private const float BookmarkOvershoot = 28f;
    private const float HeadingOvershoot = 14f;
    private const float BodyOvershoot = 20f;
    private const float CloseOvershoot = 14f;
    private const float ExitDuration = 0.44f;
    private const float HeadingExitDelay = 0.11f;
    private const float BookmarkExitDelay = 0.23f;
    private const float OffscreenPadding = 8f;

    private string[] activePassages;
    private string defaultHeading;
    private string missionAfterNarration;
    private Coroutine typingRoutine;
    private Coroutine entranceRoutine;
    private Coroutine closeRoutine;
    private Coroutine exitRoutine;
    private RectTransform viewport;
    private RectTransform closeBox;
    private Vector2 bookmarkPosition;
    private Vector2 headingPosition;
    private Vector2 bodyPosition;
    private Vector2 closePosition;
    private int passageIndex;
    private bool isTyping;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one Narration Controller can be active at a time.", this);
            enabled = false;
            return;
        }

        Instance = this;

        if (headingText != null)
            defaultHeading = headingText.text;

        if (layout != null && bookmark != null && headingBox != null && bodyBox != null)
        {
            viewport = layout.parent as RectTransform;
            bookmarkPosition = bookmark.anchoredPosition;
            headingPosition = headingBox.anchoredPosition;
            bodyPosition = bodyBox.anchoredPosition;
            closeBox = closeButton != null ? closeButton.transform as RectTransform : null;
            if (closeBox != null)
                closePosition = closeBox.anchoredPosition;
        }

        if (narrationPanel != null)
            narrationPanel.SetActive(false);

        if (narrationText != null)
            narrationText.SetText(string.Empty);

        SetCloseButtonVisible(false);
    }

    private IEnumerator Start()
    {
        // Let the mission and other scene controllers finish their Start methods first.
        yield return null;

        // ChapterController owns the ordered title-card -> narration flow when present.
        if (playOpeningOnStart && ChapterController.Instance == null)
            Play(openingSequence);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        if (IsNarrationActive && viewport != null)
            FitLayoutToViewport();
    }

    public bool Play(NarrationSequenceSO sequence) =>
        Play(sequence, missionToStartAfterOpening);

    public bool Play(NarrationSequenceSO sequence, string missionIdToStartAfter) =>
        PlayPassages(sequence != null ? sequence.Passages : null, missionIdToStartAfter);

    public bool PlayReflection(string heading, string reflection) =>
        PlayPassages(new[] { reflection }, null, heading, revealImmediately: true);

    private bool PlayPassages(
        string[] passages, string missionId, string heading = null, bool revealImmediately = false)
    {
        if (IsNarrationActive || !HasPassages(passages))
            return false;

        if (narrationPanel == null || narrationText == null)
        {
            Debug.LogError("Narration Controller is missing its UI references.", this);
            return false;
        }

        activePassages = passages;
        missionAfterNarration = missionId;
        passageIndex = 0;
        IsNarrationActive = true;
        if (headingText != null)
            headingText.SetText(heading ?? defaultHeading);

        narrationPanel.SetActive(true);
        if (viewport != null)
        {
            Canvas.ForceUpdateCanvases();
            FitLayoutToViewport();
            entranceRoutine = StartCoroutine(PlayEntrance(revealImmediately));
        }
        else
        {
            ShowCurrentPassage(revealImmediately);
        }

        return true;
    }

    private void FitLayoutToViewport()
    {
        Vector2 available = viewport.rect.size;
        Vector2 designSize = layout.rect.size;
        // Scale uniformly around the layout's top-left anchor to preserve the silhouette.
        float scale = Mathf.Min(available.x / designSize.x, available.y / designSize.y);
        if (scale > 0f && layout.localScale.x != scale)
            layout.localScale = new Vector3(scale, scale, 1f);
    }

    private IEnumerator PlayEntrance(bool revealImmediately)
    {
        bool passageStarted = false;
        float elapsed = 0f;

        while (true)
        {
            SlideIn(bookmark, bookmarkPosition, BookmarkOffscreenOffset, elapsed / BookmarkDuration, BookmarkOvershoot);
            SlideIn(headingBox, headingPosition, HeadingOffscreenOffset,
                (elapsed - HeadingStart) / HeadingDuration, HeadingOvershoot);
            SlideIn(bodyBox, bodyPosition, FromBelow(bodyPosition), (elapsed - BodyStart) / BodyDuration, BodyOvershoot);

            if (!passageStarted && elapsed >= BodyStart)
            {
                passageStarted = true;
                ShowCurrentPassage(revealImmediately, elapsed - BodyStart);
            }

            if (elapsed >= BodyStart + BodyDuration)
                break;

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        entranceRoutine = null;
    }

    private Vector2 BookmarkOffscreenOffset =>
        Vector2.up * (bookmark.rect.height - bookmarkPosition.y + OffscreenPadding);

    private Vector2 HeadingOffscreenOffset =>
        Vector2.left * (headingPosition.x + headingBox.rect.width + OffscreenPadding);

    private Vector2 FromBelow(Vector2 settledPosition)
    {
        float viewportHeight = viewport.rect.height / layout.localScale.y;
        return Vector2.down * (viewportHeight + settledPosition.y + OffscreenPadding);
    }

    private static void SlideIn(
        RectTransform piece, Vector2 settledPosition, Vector2 offset, float progress, float overshoot)
    {
        const float overshootAt = 0.72f;
        float approach = Mathf.Clamp01(progress / overshootAt);
        float settle = Mathf.Clamp01((progress - overshootAt) / (1f - overshootAt));
        float remaining = 1f - approach;
        // Keep the landing bounce in layout units so longer slides don't bounce farther.
        float bounce = Mathf.SmoothStep(0f, 1f, approach) * (1f - Mathf.SmoothStep(0f, 1f, settle));
        piece.anchoredPosition =
            settledPosition + offset * (remaining * remaining * remaining) - offset.normalized * (overshoot * bounce);
    }

    private static void SlideOut(RectTransform piece, Vector2 start, Vector2 destination, float elapsed)
    {
        float progress = Mathf.Clamp01(elapsed / ExitDuration);
        piece.anchoredPosition = Vector2.LerpUnclamped(start, destination, progress * progress);
    }

    public bool AdvanceActiveNarration()
    {
        if (!IsNarrationActive)
            return false;

        if (entranceRoutine != null || exitRoutine != null)
            return true;

        if (isTyping)
        {
            FinishTypingImmediately();
            return true;
        }

        passageIndex++;
        if (passageIndex >= activePassages.Length)
            CloseNarration();
        else
            ShowCurrentPassage();

        return true;
    }

    public void CloseNarration()
    {
        if (!IsNarrationActive || exitRoutine != null)
            return;

        if (entranceRoutine != null)
            StopCoroutine(entranceRoutine);
        if (closeRoutine != null)
            StopCoroutine(closeRoutine);
        entranceRoutine = null;
        closeRoutine = null;
        StopTyping();

        if (viewport != null)
            exitRoutine = StartCoroutine(PlayExit());
        else
            CompleteNarration();
    }

    private IEnumerator PlayExit()
    {
        Vector2 bookmarkStart = bookmark.anchoredPosition;
        Vector2 headingStart = headingBox.anchoredPosition;
        Vector2 bodyStart = bodyBox.anchoredPosition;
        bool closeVisible = closeBox != null && closeButton.activeSelf;
        Vector2 closeStart = closeVisible ? closeBox.anchoredPosition : Vector2.zero;
        float elapsed = 0f;

        while (true)
        {
            SlideOut(bodyBox, bodyStart, bodyPosition + FromBelow(bodyPosition), elapsed);
            if (closeVisible)
                SlideOut(closeBox, closeStart, closePosition + FromBelow(closePosition), elapsed);
            SlideOut(headingBox, headingStart, headingPosition + HeadingOffscreenOffset, elapsed - HeadingExitDelay);
            SlideOut(bookmark, bookmarkStart, bookmarkPosition + BookmarkOffscreenOffset, elapsed - BookmarkExitDelay);

            if (elapsed >= BookmarkExitDelay + ExitDuration)
                break;

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        CompleteNarration();
    }

    private void ShowCurrentPassage(bool revealImmediately = false, float slideElapsed = 0f)
    {
        narrationText.SetText(activePassages[passageIndex]);

        bool isFinalPassage = passageIndex == activePassages.Length - 1;
        if (isFinalPassage && closeBox != null && viewport != null && slideElapsed < BodyDuration)
            closeRoutine = StartCoroutine(SlideCloseButton(slideElapsed));
        else
        {
            if (isFinalPassage && closeBox != null)
                closeBox.anchoredPosition = closePosition;
            SetCloseButtonVisible(isFinalPassage);
        }

        if (revealImmediately || secondsPerCharacter <= 0f)
        {
            FinishTypingImmediately();
            return;
        }

        narrationText.maxVisibleCharacters = 0;
        narrationText.ForceMeshUpdate();
        typingRoutine = StartCoroutine(RevealPassage(narrationText.textInfo.characterCount));
    }

    private IEnumerator SlideCloseButton(float elapsed)
    {
        SlideIn(closeBox, closePosition, FromBelow(closePosition), elapsed / BodyDuration, CloseOvershoot);
        SetCloseButtonVisible(true);
        while (elapsed < BodyDuration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            SlideIn(closeBox, closePosition, FromBelow(closePosition), elapsed / BodyDuration, CloseOvershoot);
        }

        closeRoutine = null;
    }

    private IEnumerator RevealPassage(int characterCount)
    {
        isTyping = true;
        var wait = new WaitForSecondsRealtime(secondsPerCharacter);
        for (int visibleCharacters = 1; visibleCharacters <= characterCount; visibleCharacters++)
        {
            narrationText.maxVisibleCharacters = visibleCharacters;
            yield return wait;
        }

        isTyping = false;
        typingRoutine = null;
    }

    private void FinishTypingImmediately()
    {
        StopTyping();
        narrationText.maxVisibleCharacters = int.MaxValue;
    }

    private void StopTyping()
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        typingRoutine = null;
        isTyping = false;
    }

    private void CompleteNarration()
    {
        exitRoutine = null;
        activePassages = null;
        IsNarrationActive = false;
        narrationText.SetText(string.Empty);
        SetCloseButtonVisible(false);
        narrationPanel.SetActive(false);

        string missionId = missionAfterNarration;
        missionAfterNarration = null;
        if (!string.IsNullOrWhiteSpace(missionId) && MissionController.Instance != null)
            MissionController.Instance.StartMission(missionId);
    }

    private static bool HasPassages(string[] passages)
    {
        if (passages == null || passages.Length == 0)
            return false;

        foreach (string passage in passages)
        {
            if (string.IsNullOrWhiteSpace(passage))
                return false;
        }

        return true;
    }

    private void SetCloseButtonVisible(bool visible)
    {
        if (closeButton != null)
            closeButton.SetActive(visible);
    }
}
