using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class SocialInterruptionMinigame : MonoBehaviour
{
    [Header("Song Settings")]
    [SerializeField, Min(1)] private int chordsToWin = 5;
    [SerializeField, Min(50f)] private float chordSpeed = 230f;
    [SerializeField, Min(10f)] private float hitWindow = 62f;
    [SerializeField, Min(0.05f)] private float simultaneousGraceSeconds = 0.18f;
    [SerializeField, Min(0f)] private float nextChordDelay = 0.65f;

    [Header("Note Highway")]
    [SerializeField] private RectTransform noteContainer;
    [SerializeField] private RectTransform hitFrame;
    [SerializeField] private RectTransform chordTemplate;

    [Header("Hierarchy UI")]
    [SerializeField] private TMP_Text chordCountText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private TMP_Text qButtonLabel;
    [SerializeField] private TMP_Text eButtonLabel;

    [Header("Character Visuals")]
    [SerializeField] private SocialInterruptionCharacterVisual playerVisual;
    [SerializeField] private SocialInterruptionCharacterVisual npcVisual;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip failClip;

    [Header("Events")]
    [SerializeField] private UnityEvent onGameCompleted;

    private AudioVolumeSource resultAudio;

    private readonly HashSet<RhythmInput> chordPresses = new HashSet<RhythmInput>();
    private System.Random random;
    private RectTransform activeChord;
    private TMP_Text[] activeLabels;
    private RhythmInput firstInput;
    private RhythmInput secondInput;
    private int completedChords;
    private int receivedPressCount;
    private float delayRemaining;
    private float graceRemaining;
    private bool chordActive;
    private bool gameComplete;
    private bool isConfigured;
    private bool waitingForStart;

    public int CompletedChords => completedChords;

    private void Awake()
    {
        isConfigured = noteContainer != null && hitFrame != null && chordTemplate != null;
        if (!isConfigured)
        {
            Debug.LogError(
                "SocialInterruptionMinigame is using an outdated scene layout. Exit Play Mode, then run " +
                "Tools > The Noli > Minigames > Rebuild Social Interruption Minigame.",
                this);
            enabled = false;
            return;
        }

        random = new System.Random();
        if (qButtonLabel != null)
            qButtonLabel.text = MinigameInputLabels.Q;
        if (eButtonLabel != null)
            eButtonLabel.text = MinigameInputLabels.E;
        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(StartGame);
    }

    private void Start() => ShowStartPrompt();

    private void Update()
    {
        if (!isConfigured)
            return;

        if (waitingForStart)
        {
            if (WasEPressed())
                StartGame();
            return;
        }

        if (gameComplete)
        {
            if (WasEPressed())
                ReturnToConversation();
            return;
        }

        if (!chordActive)
        {
            delayRemaining -= Time.unscaledDeltaTime;
            if (delayRemaining <= 0f)
                BeginChord();
            return;
        }

        activeChord.anchoredPosition += Vector2.up * (chordSpeed * Time.unscaledDeltaTime);
        ReadKeyboardPresses();

        if (chordPresses.Count > 0)
        {
            graceRemaining -= Time.unscaledDeltaTime;
            if (graceRemaining <= 0f)
            {
                bool isExactChord = SocialInterruptionPromptSequence.IsExactChord(
                    firstInput,
                    secondInput,
                    chordPresses,
                    receivedPressCount);
                ResolveChord(
                    isExactChord ? SocialInterruptionChordResult.Perfect : SocialInterruptionChordResult.WrongChord,
                    isExactChord ? "Perfect chord!" : "Press only the two shown keys!");
            }
        }

        if (chordActive && activeChord.anchoredPosition.y > HitFrameY + hitWindow)
            ResolveChord(SocialInterruptionChordResult.Miss, "Miss!");
    }

    public void StartGame()
    {
        if (!isConfigured)
            return;

        if (gameComplete)
        {
            ReturnToConversation();
            return;
        }

        waitingForStart = false;
        playerVisual?.ResetPose();
        npcVisual?.ResetPose();
        ClearActiveChord();
        completedChords = 0;
        delayRemaining = 0f;
        chordActive = false;
        gameComplete = false;
        chordPresses.Clear();
        if (resultPanel != null)
            resultPanel.SetActive(false);
        if (instructionText != null)
            instructionText.text = MinigameInputLabels.UsesTouch
                ? "Tap both shown buttons together when the pair is inside the frame."
                : "Press both keys together — arrows or WASD — inside the frame";
        SetFeedback(string.Empty, Color.white);
        RefreshChordCount();
    }

    public void SubmitInput(RhythmInput input)
    {
        if (!chordActive)
            return;

        float distanceFromFrame = activeChord.anchoredPosition.y - HitFrameY;
        if (distanceFromFrame < -hitWindow)
        {
            ResolveChord(SocialInterruptionChordResult.TooEarly, "Too early!");
            return;
        }
        if (distanceFromFrame > hitWindow)
        {
            ResolveChord(SocialInterruptionChordResult.Miss, "Miss!");
            return;
        }

        if (input != firstInput && input != secondInput)
        {
            ResolveChord(SocialInterruptionChordResult.WrongChord, "Wrong chord!");
            return;
        }

        if (chordPresses.Count == 0)
            graceRemaining = simultaneousGraceSeconds;
        receivedPressCount++;
        if (receivedPressCount > 2)
        {
            ResolveChord(SocialInterruptionChordResult.WrongChord, "Too many keys!");
            return;
        }
        chordPresses.Add(input);
    }

    public void PressUp() => SubmitInput(RhythmInput.Up);
    public void PressDown() => SubmitInput(RhythmInput.Down);
    public void PressLeft() => SubmitInput(RhythmInput.Left);
    public void PressRight() => SubmitInput(RhythmInput.Right);
    public void PressQ() => SubmitInput(RhythmInput.Q);
    public void PressE() => SubmitInput(RhythmInput.E);

    private void BeginChord()
    {
        ClearActiveChord();
        List<RhythmInput> pair = SocialInterruptionPromptSequence.Create(random, 2, 2);
        firstInput = pair[0];
        secondInput = pair[1];
        chordPresses.Clear();
        receivedPressCount = 0;

        activeChord = Instantiate(chordTemplate, noteContainer);
        activeChord.name = $"Moving Chord ({firstInput} + {secondInput})";
        activeChord.gameObject.SetActive(true);
        activeChord.anchoredPosition = new Vector2(0f, -noteContainer.rect.height * 0.5f - 65f);
        activeLabels = activeChord.GetComponentsInChildren<TMP_Text>(true);
        if (activeLabels.Length >= 2)
        {
            activeLabels[0].text = GetLabel(firstInput);
            activeLabels[1].text = GetLabel(secondInput);
        }

        chordActive = true;
        SetFeedback(string.Empty, Color.white);
        RefreshChordCount();
    }

    private void ReadKeyboardPresses()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            SubmitInput(RhythmInput.Up);
        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            SubmitInput(RhythmInput.Down);
        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            SubmitInput(RhythmInput.Left);
        if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            SubmitInput(RhythmInput.Right);
        if (keyboard.qKey.wasPressedThisFrame) SubmitInput(RhythmInput.Q);
        if (keyboard.eKey.wasPressedThisFrame) SubmitInput(RhythmInput.E);
    }

    private void ResolveChord(SocialInterruptionChordResult result, string message)
    {
        bool succeeded = result == SocialInterruptionChordResult.Perfect;
        AudioVolumeSource.PlayMinigameFeedback(gameObject, ref resultAudio, succeeded ? successClip : failClip);
        chordActive = false;
        chordPresses.Clear();
        receivedPressCount = 0;
        Color resultColor = succeeded
            ? new Color(0.12f, 0.48f, 0.25f)
            : new Color(0.78f, 0.08f, 0.10f);
        SetChordColor(resultColor, !succeeded);
        SetFeedback(message, succeeded
            ? new Color(0.42f, 0.86f, 0.55f)
            : new Color(0.95f, 0.38f, 0.36f));
        playerVisual?.PlayReaction(result);
        npcVisual?.PlayReaction(result);

        if (activeChord != null)
        {
            GameObject resolvedChord = activeChord.gameObject;
            activeChord = null;
            activeLabels = null;
            StartCoroutine(DestroyAfterRealtime(resolvedChord, 0.4f));
        }

        if (succeeded)
            completedChords++;

        if (completedChords >= chordsToWin)
        {
            gameComplete = true;
            resultPanel.SetActive(true);
            resultText.text = "Congratulations!\nYou handled every prompt.\n\n" + MinigameInputLabels.ReturnPrompt();
            SetActionButtonLabel("RETURN");
            onGameCompleted?.Invoke();
        }
        else
        {
            delayRemaining = nextChordDelay;
            RefreshChordCount();
        }
    }

    private void ShowStartPrompt()
    {
        waitingForStart = true;
        gameComplete = false;
        if (resultPanel != null)
            resultPanel.SetActive(true);
        if (resultText != null)
            resultText.text = "SOCIAL INTERRUPTION\n\n" + MinigameInputLabels.StartPrompt();
        SetActionButtonLabel("START");
    }

    private void ReturnToConversation()
    {
        MinigameTransitionController.TryComplete(gameObject.scene.name);
    }

    private void SetActionButtonLabel(string label)
    {
        if (playAgainButton == null)
            return;
        TMP_Text buttonLabel = playAgainButton.GetComponentInChildren<TMP_Text>(true);
        if (buttonLabel != null)
            buttonLabel.text = label;
    }

    private static bool WasEPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.eKey.wasPressedThisFrame;
    }

    private static System.Collections.IEnumerator DestroyAfterRealtime(
        GameObject target,
        float delaySeconds)
    {
        yield return new WaitForSecondsRealtime(delaySeconds);
        if (target != null)
            Destroy(target);
    }

    private bool IsInsideHitWindow()
    {
        return activeChord != null &&
               Mathf.Abs(activeChord.anchoredPosition.y - HitFrameY) <= hitWindow;
    }

    private float HitFrameY => noteContainer.InverseTransformPoint(hitFrame.position).y;

    private void SetChordColor(Color color, bool failed)
    {
        if (activeChord == null)
            return;
        foreach (Image image in activeChord.GetComponentsInChildren<Image>(true))
            image.color = color;
        if (activeLabels == null)
            return;
        foreach (TMP_Text label in activeLabels)
            label.color = failed ? new Color(1f, 0.72f, 0.72f) : Color.white;
    }

    private void ClearActiveChord()
    {
        if (activeChord != null)
            Destroy(activeChord.gameObject);
        activeChord = null;
    }

    private void RefreshChordCount()
    {
        if (chordCountText != null)
            chordCountText.text = $"CHORD {Mathf.Min(completedChords + 1, chordsToWin)} / {chordsToWin}";
    }

    private void SetFeedback(string message, Color color)
    {
        if (feedbackText == null)
            return;
        feedbackText.text = message;
        feedbackText.color = color;
    }

    private static string GetLabel(RhythmInput input)
    {
        switch (input)
        {
            case RhythmInput.Up: return "↑";
            case RhythmInput.Down: return "↓";
            case RhythmInput.Left: return "←";
            case RhythmInput.Right: return "→";
            case RhythmInput.Q: return MinigameInputLabels.Q;
            case RhythmInput.E: return MinigameInputLabels.E;
            default: return input.ToString();
        }
    }
}
