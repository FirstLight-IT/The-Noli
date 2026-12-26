using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GreetingEtiquetteMinigame : MonoBehaviour
{
    private enum GamePhase
    {
        PreparingPlayback,
        ShowingCue,
        BetweenCues,
        AwaitingInput,
        ShowingRoundFeedback,
        Complete
    }

    [Header("Challenge")]
    [SerializeField, Min(1)] private int combinationsToComplete = 5;
    [SerializeField, Min(1)] private int minimumSequenceLength = 3;
    [SerializeField, Min(1)] private int maximumSequenceLength = 4;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float preparationSeconds = 0.8f;
    [SerializeField, Min(0.05f)] private float highlightSeconds = 0.85f;
    [SerializeField, Min(0f)] private float highlightGapSeconds = 0.18f;
    [SerializeField, Min(0f)] private float roundFeedbackSeconds = 0.9f;

    [Header("Speech Bubble Playback")]
    [SerializeField] private Image speechBubble;
    [SerializeField] private Sprite[] speechBubbleFrames;
    [SerializeField, Min(1f)] private float speechBubbleFramesPerSecond = 6f;
    [SerializeField] private Image speechCue;
    [SerializeField] private TMP_Text speechCueLabel;

    [Header("Playable Hierarchy Keys")]
    [SerializeField] private Image upKey;
    [SerializeField] private Image downKey;
    [SerializeField] private Image leftKey;
    [SerializeField] private Image rightKey;
    [SerializeField] private Image qKey;
    [SerializeField] private Image eKey;

    [Header("Hierarchy UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text sequenceLengthText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text inputHint;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultBodyText;

    [Header("Character Visuals")]
    [SerializeField] private GreetingEtiquetteCharacterVisual playerVisual;
    [SerializeField] private GreetingEtiquetteCharacterVisual gentlemanVisual;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip failClip;

    [Header("Events")]
    [SerializeField] private UnityEvent onGameCompleted;

    private AudioVolumeSource resultAudio;

    private readonly List<GreetingEtiquetteInput> currentSequence = new List<GreetingEtiquetteInput>();
    private readonly Color correctColor = new Color(0.22f, 0.72f, 0.48f);
    private readonly Color incorrectColor = new Color(0.82f, 0.18f, 0.18f);

    private System.Random random;
    private GamePhase phase;
    private float phaseRemaining;
    private float bubbleElapsed;
    private int currentRoundIndex;
    private int playbackIndex;
    private int playerInputIndex;
    private bool retryCurrentRound;
    private bool isConfigured;
    private bool waitingForStart;

    private static string GameTitle => GameLanguage.IsFilipino ? "WASTONG PAGBATI" : "GREETING ETIQUETTE";

    public int CompletedCombinations => currentRoundIndex;
    public int CurrentSequenceLength => currentSequence.Count;
    public bool IsComplete => phase == GamePhase.Complete;

    private void Awake()
    {
        isConfigured = upKey != null && downKey != null && leftKey != null && rightKey != null &&
                       qKey != null && eKey != null && roundText != null && instructionText != null &&
                       speechBubble != null && speechBubbleFrames != null && speechBubbleFrames.Length > 0 &&
                       speechCue != null && speechCueLabel != null;
        if (!isConfigured)
        {
            Debug.LogError(
                "GreetingEtiquetteMinigame is missing its keypad or speech bubble references. Exit Play Mode, " +
                "then run Tools > The Noli > Minigames > Rebuild Greeting Etiquette Minigame.",
                this);
            enabled = false;
            return;
        }

        random = new System.Random();
        TMP_Text qLabel = qKey.GetComponentInChildren<TMP_Text>(true);
        TMP_Text eLabel = eKey.GetComponentInChildren<TMP_Text>(true);
        if (qLabel != null)
            qLabel.text = MinigameInputLabels.Q;
        if (eLabel != null)
            eLabel.text = MinigameInputLabels.E;
        if (titleText != null)
            titleText.text = GameTitle;
        if (inputHint != null)
        {
            string actionKeys = $"{MinigameInputLabels.Q}/{MinigameInputLabels.E}";
            inputHint.text = (GameLanguage.IsFilipino, MinigameInputLabels.UsesTouch) switch
            {
                (true, true) => $"Mga palaso at {actionKeys}",
                (true, false) => $"Mga arrow key at {actionKeys}",
                (false, true) => $"Arrow buttons and {actionKeys}",
                _ => $"Arrow keys and {actionKeys}"
            };
        }
        speechCue.gameObject.SetActive(false);
        speechBubble.gameObject.SetActive(false);
    }

    private void Start() => ShowStartPrompt();

    private void OnValidate()
    {
        maximumSequenceLength = Mathf.Max(minimumSequenceLength, maximumSequenceLength);
    }

    private void Update()
    {
        if (!isConfigured)
            return;

        if (waitingForStart)
        {
            if (WasEPressed())
                RestartGame();
            return;
        }

        if (phase == GamePhase.Complete)
        {
            if (WasEPressed())
                ReturnToMission();
            return;
        }

        if (phase == GamePhase.AwaitingInput)
        {
            ReadKeyboardPresses();
            return;
        }

        float deltaTime = Time.unscaledDeltaTime;
        if (speechBubble.gameObject.activeSelf)
        {
            bubbleElapsed += deltaTime;
            int frame = Mathf.FloorToInt(bubbleElapsed * speechBubbleFramesPerSecond) % speechBubbleFrames.Length;
            speechBubble.sprite = speechBubbleFrames[frame];
        }

        phaseRemaining -= deltaTime;
        if (phaseRemaining > 0f)
            return;

        switch (phase)
        {
            case GamePhase.PreparingPlayback:
                BeginNextCue();
                break;
            case GamePhase.ShowingCue:
                speechCue.gameObject.SetActive(false);
                phase = GamePhase.BetweenCues;
                phaseRemaining = highlightGapSeconds;
                break;
            case GamePhase.BetweenCues:
                if (playbackIndex < currentSequence.Count)
                    BeginNextCue();
                else
                    BeginPlayerInput();
                break;
            case GamePhase.ShowingRoundFeedback:
                if (currentRoundIndex >= combinationsToComplete)
                    FinishGame();
                else if (retryCurrentRound)
                    SchedulePlayback(true);
                else
                    BeginRound();
                break;
        }
    }

    public void RestartGame()
    {
        if (!isConfigured)
            return;

        if (phase == GamePhase.Complete)
        {
            ReturnToMission();
            return;
        }

        waitingForStart = false;
        playerVisual?.ResetPose();
        gentlemanVisual?.ResetPose();
        currentRoundIndex = 0;
        playerInputIndex = 0;
        if (resultPanel != null)
            resultPanel.SetActive(false);
        BeginRound();
    }

    public void SubmitInput(GreetingEtiquetteInput input)
    {
        if (phase != GamePhase.AwaitingInput || playerInputIndex >= currentSequence.Count)
            return;

        GreetingEtiquetteInput expected = currentSequence[playerInputIndex];
        if (input != expected)
        {
            AudioVolumeSource.PlayMinigameFeedback(gameObject, ref resultAudio, failClip);
            BeginRoundFeedback(agreed: false);
            SetFeedback(GameLanguage.IsFilipino
                ? "Subukan ulit. Panoorin muli ang parehong pagbati."
                : "Not quite. Watch the same greeting again.", incorrectColor);
            instructionText.text = GameLanguage.IsFilipino ? "Maling pagkakasunod-sunod" : "Sequence interrupted";
            return;
        }

        playerInputIndex++;
        SetFeedback($"{playerInputIndex} / {currentSequence.Count}", correctColor);

        if (playerInputIndex < currentSequence.Count)
        {
            if (playerInputIndex == 1)
                playerVisual?.Talk();
            return;
        }

        currentRoundIndex++;
        AudioVolumeSource.PlayMinigameFeedback(gameObject, ref resultAudio, successClip);
        BeginRoundFeedback(agreed: true);
        instructionText.text = GameLanguage.IsFilipino ? "Tama ang iyong pagbati" : "Greeting returned correctly";
        string feedback = (GameLanguage.IsFilipino, currentRoundIndex >= combinationsToComplete) switch
        {
            (true, true) => "Tama ang lahat ng pindot.",
            (true, false) => "Tama! Maghanda sa susunod na pagbati.",
            (false, true) => "Perfect recall.",
            _ => "Correct! Prepare for the next greeting."
        };
        SetFeedback(feedback, correctColor);
        RefreshProgress();
    }

    public void PressUp() => SubmitInput(GreetingEtiquetteInput.Up);
    public void PressDown() => SubmitInput(GreetingEtiquetteInput.Down);
    public void PressLeft() => SubmitInput(GreetingEtiquetteInput.Left);
    public void PressRight() => SubmitInput(GreetingEtiquetteInput.Right);
    public void PressQ() => SubmitInput(GreetingEtiquetteInput.Q);
    public void PressE() => SubmitInput(GreetingEtiquetteInput.E);

    private void BeginRound()
    {
        int sequenceLength = GreetingEtiquetteSequence.GetLengthForRound(
            currentRoundIndex,
            combinationsToComplete,
            minimumSequenceLength,
            maximumSequenceLength);
        currentSequence.Clear();
        currentSequence.AddRange(GreetingEtiquetteSequence.Create(random, sequenceLength));
        RefreshProgress();
        SchedulePlayback(false);
    }

    private void SchedulePlayback(bool isRetry)
    {
        playbackIndex = 0;
        playerInputIndex = 0;
        bubbleElapsed = 0f;
        speechBubble.sprite = speechBubbleFrames[0];
        speechCue.gameObject.SetActive(false);
        speechBubble.gameObject.SetActive(true);
        phase = GamePhase.PreparingPlayback;
        phaseRemaining = preparationSeconds;
        instructionText.text = GameLanguage.IsFilipino
            ? "Tingnan ang mga simbolo sa lobo ng usapan"
            : "Watch the keys in the speech bubble";
        string retryPrompt = GameLanguage.IsFilipino
            ? "Tingnan muli ang parehong pagkakasunod-sunod."
            : "Watch the same sequence again.";
        SetFeedback(isRetry ? retryPrompt : string.Empty, Color.white);
    }

    private void BeginNextCue()
    {
        gentlemanVisual?.Talk();
        GreetingEtiquetteInput input = currentSequence[playbackIndex++];
        speechCue.sprite = GetKeyImage(input).sprite;
        speechCueLabel.text = input switch
        {
            GreetingEtiquetteInput.Q => MinigameInputLabels.Q,
            GreetingEtiquetteInput.E => MinigameInputLabels.E,
            _ => string.Empty
        };
        speechCue.gameObject.SetActive(true);
        phase = GamePhase.ShowingCue;
        phaseRemaining = highlightSeconds;
    }

    private void BeginPlayerInput()
    {
        gentlemanVisual?.ResetPose();
        speechBubble.gameObject.SetActive(false);
        phase = GamePhase.AwaitingInput;
        playerInputIndex = 0;
        instructionText.text = (GameLanguage.IsFilipino, MinigameInputLabels.UsesTouch) switch
        {
            (true, true) => "Pindutin sa tamang ayos ang mga button na ipinakita.",
            (true, false) => "Pindutin sa tamang ayos ang mga key na ipinakita.",
            (false, true) => "Tap the matching buttons in order.",
            _ => "Press the matching keys in order."
        };
        SetFeedback($"0 / {currentSequence.Count}", Color.white);
    }

    private void BeginRoundFeedback(bool agreed)
    {
        // End any input speech even if the player has no reaction clip assigned.
        float playerReaction = playerVisual != null ? playerVisual.React(agreed) : 0f;
        if (playerReaction <= 0f)
            playerVisual?.ResetPose();

        float gentlemanReaction = gentlemanVisual != null ? gentlemanVisual.React(agreed) : 0f;
        retryCurrentRound = !agreed;
        phase = GamePhase.ShowingRoundFeedback;
        phaseRemaining = Mathf.Max(roundFeedbackSeconds, Mathf.Max(playerReaction, gentlemanReaction));
    }

    private void FinishGame()
    {
        phase = GamePhase.Complete;
        instructionText.text = GameLanguage.IsFilipino ? "Natapos ang lahat ng pagbati" : "All greetings completed";
        SetFeedback(GameLanguage.IsFilipino ? "Tama ang lahat ng pindot." : "Perfect recall.", correctColor);
        RefreshProgress();

        if (resultPanel != null)
            resultPanel.SetActive(true);
        if (resultTitleText != null)
            resultTitleText.text = GameLanguage.IsFilipino ? "MAHUSAY NA PAGBATI" : "ETIQUETTE MASTERED";
        if (resultBodyText != null)
        {
            string message = GameLanguage.IsFilipino
                ? "Mahusay! Naalala at nasundan mo ang lahat ng pagbati."
                : "Congratulations! You remembered and returned all five greeting patterns.";
            resultBodyText.text = message + "\n\n" + MinigameInputLabels.ReturnPrompt();
        }
        SetActionButtonLabel(MinigameInputLabels.ReturnLabel);
        onGameCompleted?.Invoke();
    }

    private void ShowStartPrompt()
    {
        waitingForStart = true;
        if (resultPanel != null)
            resultPanel.SetActive(true);
        if (resultTitleText != null)
            resultTitleText.text = GameTitle;
        if (resultBodyText != null)
        {
            string actionKeys = $"{MinigameInputLabels.Q}/{MinigameInputLabels.E}";
            string controls = (GameLanguage.IsFilipino, MinigameInputLabels.UsesTouch) switch
            {
                (true, true) => $"Tingnan ang lobo ng usapan. Pindutin ang mga palaso at {actionKeys} ayon sa ipinakitang ayos.",
                (true, false) => $"Tingnan ang lobo ng usapan. Pindutin ang mga arrow key at {actionKeys} ayon sa ipinakitang ayos.",
                (false, true) => $"Watch the speech bubble. Tap the matching arrow and {actionKeys} buttons in order.",
                _ => $"Watch the speech bubble. Press the matching arrow keys and {actionKeys} in order."
            };
            resultBodyText.text = controls + "\n\n" + MinigameInputLabels.StartPrompt();
        }
        SetActionButtonLabel(MinigameInputLabels.StartLabel);
    }

    private void ReturnToMission()
    {
        MinigameTransitionController.TryComplete(gameObject.scene.name);
    }

    private void SetActionButtonLabel(string label)
    {
        if (resultPanel == null)
            return;
        Button actionButton = resultPanel.GetComponentInChildren<Button>(true);
        TMP_Text buttonLabel = actionButton != null
            ? actionButton.GetComponentInChildren<TMP_Text>(true)
            : null;
        if (buttonLabel != null)
            buttonLabel.text = label;
    }

    private static bool WasEPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.eKey.wasPressedThisFrame;
    }

    private void ReadKeyboardPresses()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.upArrowKey.wasPressedThisFrame) SubmitInput(GreetingEtiquetteInput.Up);
        if (keyboard.downArrowKey.wasPressedThisFrame) SubmitInput(GreetingEtiquetteInput.Down);
        if (keyboard.leftArrowKey.wasPressedThisFrame) SubmitInput(GreetingEtiquetteInput.Left);
        if (keyboard.rightArrowKey.wasPressedThisFrame) SubmitInput(GreetingEtiquetteInput.Right);
        if (keyboard.qKey.wasPressedThisFrame) SubmitInput(GreetingEtiquetteInput.Q);
        if (keyboard.eKey.wasPressedThisFrame) SubmitInput(GreetingEtiquetteInput.E);
    }

    private void RefreshProgress()
    {
        string roundLabel = GameLanguage.IsFilipino ? "PAGBATI" : "GREETING";
        roundText.text = $"{roundLabel} {Mathf.Min(currentRoundIndex + 1, combinationsToComplete)} / {combinationsToComplete}";
        if (sequenceLengthText != null)
        {
            int displayedLength = currentRoundIndex >= combinationsToComplete
                ? maximumSequenceLength
                : GreetingEtiquetteSequence.GetLengthForRound(
                    currentRoundIndex,
                    combinationsToComplete,
                    minimumSequenceLength,
                    maximumSequenceLength);
            sequenceLengthText.text = GameLanguage.IsFilipino ? $"{displayedLength} NA PINDOT" : $"{displayedLength} KEY PATTERN";
        }
    }

    private void SetFeedback(string message, Color color)
    {
        if (feedbackText == null)
            return;
        feedbackText.text = message;
        feedbackText.color = color;
    }

    private Image GetKeyImage(GreetingEtiquetteInput input)
    {
        switch (input)
        {
            case GreetingEtiquetteInput.Up: return upKey;
            case GreetingEtiquetteInput.Down: return downKey;
            case GreetingEtiquetteInput.Left: return leftKey;
            case GreetingEtiquetteInput.Right: return rightKey;
            case GreetingEtiquetteInput.Q: return qKey;
            default: return eKey;
        }
    }
}
