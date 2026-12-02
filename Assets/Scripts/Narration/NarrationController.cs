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

    [Header("Opening Sequence")]
    [SerializeField] private bool playOpeningOnStart = true;
    [SerializeField] private NarrationSequenceSO openingSequence;
    [SerializeField] private string missionToStartAfterOpening;

    [Header("Text")]
    [SerializeField, Min(0f)] private float secondsPerCharacter = 0.025f;

    private string[] activePassages;
    private string defaultHeading;
    private string missionAfterNarration;
    private Coroutine typingRoutine;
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

        if (narrationPanel != null)
            narrationPanel.SetActive(false);

        if (narrationText != null)
            narrationText.SetText(string.Empty);

        if (closeButton != null)
            closeButton.SetActive(false);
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
        ShowCurrentPassage(revealImmediately);
        return true;
    }

    public bool AdvanceActiveNarration()
    {
        if (!IsNarrationActive)
            return false;

        if (isTyping)
        {
            FinishTypingImmediately();
            return true;
        }

        passageIndex++;
        if (passageIndex >= activePassages.Length)
            EndNarration();
        else
            ShowCurrentPassage();

        return true;
    }

    public void CloseNarration()
    {
        if (IsNarrationActive)
            EndNarration();
    }

    private void ShowCurrentPassage(bool revealImmediately = false)
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        SetCloseButtonVisible(false);
        string passage = activePassages[passageIndex];
        narrationText.SetText(passage);
        if (revealImmediately)
        {
            FinishTypingImmediately();
            return;
        }

        narrationText.maxVisibleCharacters = 0;
        typingRoutine = StartCoroutine(RevealPassage(passage.Length));
    }

    private IEnumerator RevealPassage(int characterCount)
    {
        isTyping = true;

        if (secondsPerCharacter <= 0f)
        {
            narrationText.maxVisibleCharacters = int.MaxValue;
        }
        else
        {
            for (int visibleCharacters = 1; visibleCharacters <= characterCount; visibleCharacters++)
            {
                narrationText.maxVisibleCharacters = visibleCharacters;
                yield return new WaitForSecondsRealtime(secondsPerCharacter);
            }
        }

        isTyping = false;
        typingRoutine = null;
        ShowCloseButtonIfFinalPassage();
    }

    private void FinishTypingImmediately()
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        typingRoutine = null;
        isTyping = false;
        narrationText.maxVisibleCharacters = int.MaxValue;
        ShowCloseButtonIfFinalPassage();
    }

    private void EndNarration()
    {
        FinishTypingImmediately();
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

    private void ShowCloseButtonIfFinalPassage()
    {
        bool isFinalPassage = IsNarrationActive &&
                              passageIndex == activePassages.Length - 1;
        SetCloseButtonVisible(isFinalPassage);
    }

    private void SetCloseButtonVisible(bool visible)
    {
        if (closeButton != null)
            closeButton.SetActive(visible);
    }
}
