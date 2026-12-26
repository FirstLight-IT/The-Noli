using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class KeepingComposureMinigame : MonoBehaviour
{
    [Header("Composure")]
    [SerializeField, Range(0.05f, 0.95f)] private float startingComposure = 0.42f;
    [SerializeField, Min(0.01f)] private float composureGainPerSecond = 0.16f;
    [SerializeField, Min(0.01f)] private float composureLossPerSecond = 0.12f;

    [Header("Player Movement")]
    [SerializeField, Min(1f)] private float riseAcceleration = 1450f;
    [SerializeField, Min(1f)] private float fallAcceleration = 1200f;
    [SerializeField, Min(1f)] private float maximumSpeed = 620f;
    [SerializeField, Range(0f, 1f)] private float edgeBounce = 0.22f;
    [SerializeField, Min(0f)] private float trackPadding = 12f;

    [Header("Provocation Movement")]
    [SerializeField, Min(1f)] private float minimumProvocationSpeed = 135f;
    [SerializeField, Min(1f)] private float maximumProvocationSpeed = 390f;
    [SerializeField, Min(0.05f)] private float minimumDecisionSeconds = 0.28f;
    [SerializeField, Min(0.05f)] private float maximumDecisionSeconds = 0.85f;

    [Header("Playable Hierarchy UI")]
    [SerializeField] private RectTransform temperTrack;
    [SerializeField] private RectTransform provocationMarker;
    [SerializeField] private RectTransform composureZone;
    [SerializeField] private Image composureZoneImage;
    [SerializeField] private Slider composureMeter;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text ibarraStateText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text provocationText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private GameObject keyboardHint;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultBodyText;

    [Header("Character Visuals")]
    [SerializeField] private KeepingComposureCharacterVisual damasoVisual;
    [SerializeField] private KeepingComposureCharacterVisual ibarraVisual;

    [Header("Events")]
    [SerializeField] private UnityEvent onGameCompleted;

    private static readonly string[] EnglishProvocations =
    {
        "And haven't you observed anything more than that?",
        "It wasn't worthwhile to squander your fortune to learn so trifling a thing.",
        "Any schoolboy knows that."
    };

    private static readonly string[] FilipinoProvocations =
    {
        "At wala ka na bang nakita kundi iyan lamang?",
        "Hindi karapat-dapat na iwaldas mo ang iyong kayamanan para sa napakaliit na bagay.",
        "Sinumang musmos sa paaralan ay nalalaman iyan."
    };

    private const float ProvocationLineSeconds = 4.6f;
    private const float ControlledFeedbackSeconds = 0.8f;
    private const float ReferenceTrackHeight = 520f;

    private System.Random random;
    private float composure;
    private float composureVelocity;
    private float provocationDestination;
    private float provocationSpeed;
    private float decisionRemaining;
    private float lineRemaining;
    private float controlledRemaining;
    private float victoryReactionRemaining;
    private int provocationLineIndex;
    private bool pointerHeld;
    private bool isConfigured;
    private bool usesFilipino;
    private bool waitingForStart;

    private string GameTitle => usesFilipino ? "PANATILIHIN ANG HINAHON" : "KEEPING COMPOSURE";

    public float Composure => composure;
    public bool IsComplete { get; private set; }

    private void Awake()
    {
        isConfigured = temperTrack != null && provocationMarker != null && composureZone != null &&
                       composureMeter != null;
        if (!isConfigured)
        {
            Debug.LogError(
                "KeepingComposureMinigame is missing its playable Hierarchy references. Exit Play Mode, " +
                "then run Tools > The Noli > Minigames > Rebuild Keeping Composure Minigame.",
                this);
            enabled = false;
            return;
        }

        random = new System.Random();
        if (keyboardHint != null && MinigameInputLabels.UsesTouch)
            keyboardHint.SetActive(false);
    }

    private void Start() => ShowStartPrompt();

    private void OnDisable() => pointerHeld = false;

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

        if (IsComplete)
        {
            if (victoryReactionRemaining > 0f)
            {
                victoryReactionRemaining -= Time.unscaledDeltaTime;
                if (victoryReactionRemaining <= 0f)
                    ShowResult();
                return;
            }

            if (WasEPressed())
                ReturnToConversation();
            return;
        }

        float deltaTime = Time.unscaledDeltaTime;
        MoveComposureZone(IsRiseInputHeld(), deltaTime);
        MoveProvocation(deltaTime);
        UpdateComposure(deltaTime);
        UpdateDialogue(deltaTime);
    }

    public void RestartGame()
    {
        if (!isConfigured || victoryReactionRemaining > 0f)
            return;

        if (IsComplete)
        {
            ReturnToConversation();
            return;
        }

        waitingForStart = false;
        usesFilipino = GameLanguage.IsFilipino;
        composure = startingComposure;
        composureVelocity = 0f;
        pointerHeld = false;
        IsComplete = false;
        provocationLineIndex = 0;
        lineRemaining = ProvocationLineSeconds;
        controlledRemaining = 0f;
        victoryReactionRemaining = 0f;

        composureZone.anchoredPosition = Vector2.zero;
        provocationMarker.anchoredPosition = new Vector2(0f, GetVerticalRange(provocationMarker) * 0.45f);
        ChooseProvocationDestination();

        if (resultPanel != null)
            resultPanel.SetActive(false);
        RefreshInstructions();
        SetProvocationLine();
        RefreshPresentation(false);
    }

    public void SetPointerHeld(bool held)
    {
        if (!IsComplete)
            pointerHeld = held;
    }

    private bool IsRiseInputHeld()
    {
        Keyboard keyboard = Keyboard.current;
        return pointerHeld || (keyboard != null &&
               (keyboard.spaceKey.isPressed || keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed));
    }

    private void MoveComposureZone(bool rise, float deltaTime)
    {
        float acceleration = rise ? riseAcceleration : -fallAcceleration;
        composureVelocity = Mathf.Clamp(
            composureVelocity + acceleration * deltaTime,
            -maximumSpeed,
            maximumSpeed);

        float range = GetVerticalRange(composureZone);
        float nextY = composureZone.anchoredPosition.y + composureVelocity * TrackScale * deltaTime;
        if (nextY > range)
        {
            nextY = range;
            if (composureVelocity > 0f)
                composureVelocity = -composureVelocity * edgeBounce;
        }
        else if (nextY < -range)
        {
            nextY = -range;
            if (composureVelocity < 0f)
                composureVelocity = -composureVelocity * edgeBounce;
        }

        composureZone.anchoredPosition = new Vector2(0f, nextY);
    }

    private void MoveProvocation(float deltaTime)
    {
        decisionRemaining -= deltaTime;
        float currentY = provocationMarker.anchoredPosition.y;
        float nextY = Mathf.MoveTowards(currentY, provocationDestination, provocationSpeed * TrackScale * deltaTime);
        provocationMarker.anchoredPosition = new Vector2(0f, nextY);

        if (decisionRemaining <= 0f || Mathf.Approximately(nextY, provocationDestination))
            ChooseProvocationDestination();
    }

    private void ChooseProvocationDestination()
    {
        float range = GetVerticalRange(provocationMarker);
        provocationDestination = Mathf.Lerp(-range, range, (float)random.NextDouble());
        float pressure = Mathf.Lerp(0.75f, 1.15f, composure);
        provocationSpeed = Mathf.Lerp(
            minimumProvocationSpeed,
            maximumProvocationSpeed,
            (float)random.NextDouble()) * pressure;
        decisionRemaining = Mathf.Lerp(
            minimumDecisionSeconds,
            maximumDecisionSeconds,
            (float)random.NextDouble());
    }

    private void UpdateComposure(float deltaTime)
    {
        bool contained = IsProvocationContained();
        composure += (contained ? composureGainPerSecond : -composureLossPerSecond) * deltaTime;
        composure = Mathf.Clamp01(composure);

        if (contained)
            controlledRemaining += deltaTime;
        else
            controlledRemaining = 0f;

        RefreshPresentation(contained);

        if (composure >= 1f)
            FinishGame();
    }

    private bool IsProvocationContained()
    {
        float distance = Mathf.Abs(provocationMarker.anchoredPosition.y - composureZone.anchoredPosition.y);
        float overlapDistance = (provocationMarker.rect.height + composureZone.rect.height) * 0.5f;
        return distance <= overlapDistance;
    }

    private float GetVerticalRange(RectTransform item)
    {
        return Mathf.Max(0f, (temperTrack.rect.height - item.rect.height) * 0.5f - trackPadding * TrackScale);
    }

    private float TrackScale => temperTrack.rect.height / ReferenceTrackHeight;

    private void UpdateDialogue(float deltaTime)
    {
        lineRemaining -= deltaTime;
        if (lineRemaining > 0f)
            return;

        provocationLineIndex++;
        lineRemaining = ProvocationLineSeconds;
        SetProvocationLine();
    }

    private void SetProvocationLine()
    {
        if (provocationText == null)
            return;

        string[] lines = usesFilipino ? FilipinoProvocations : EnglishProvocations;
        provocationText.text = $"“{lines[provocationLineIndex % lines.Length]}”";
    }

    private void RefreshPresentation(bool contained)
    {
        composureMeter.value = composure;
        int percentage = Mathf.RoundToInt(composure * 100f);
        damasoVisual?.ShowComposure(percentage);
        ibarraVisual?.ShowComposure(percentage);

        if (composureZoneImage != null)
            composureZoneImage.color = contained
                ? new Color32(113, 149, 156, 221)
                : new Color32(109, 126, 144, 187);

        if (feedbackText != null && controlledRemaining >= ControlledFeedbackSeconds)
            feedbackText.text = usesFilipino ? "Mahinahon." : "Composed.";
        else if (feedbackText != null && !contained)
            feedbackText.text = usesFilipino ? "Huwag magpadala sa galit." : "Do not take the bait.";
    }

    private void FinishGame()
    {
        IsComplete = true;
        pointerHeld = false;

        victoryReactionRemaining = damasoVisual != null ? damasoVisual.PlayVictoryReaction() : 0f;
        if (victoryReactionRemaining <= 0f)
            ShowResult();
    }

    private void ShowResult()
    {
        if (resultPanel != null)
            resultPanel.SetActive(true);
        if (resultTitleText != null)
            resultTitleText.text = usesFilipino ? "NANATILING MAHINAHON" : "COMPOSURE KEPT";
        if (resultBodyText != null)
        {
            string message = usesFilipino
                ? "Binabati kita! Hindi ka napadala sa pang-uudyok ni Padre Damaso."
                : "Congratulations! You refused to give Fray Damaso the reaction he wanted.";
            resultBodyText.text = message + "\n\n" + MinigameInputLabels.ReturnPrompt();
        }
        SetActionButtonLabel(MinigameInputLabels.ReturnLabel);
        onGameCompleted?.Invoke();
    }

    private void ShowStartPrompt()
    {
        usesFilipino = GameLanguage.IsFilipino;
        waitingForStart = true;
        IsComplete = false;
        int percentage = Mathf.RoundToInt(startingComposure * 100f);
        damasoVisual?.ShowComposure(percentage);
        ibarraVisual?.ShowComposure(percentage);
        if (resultPanel != null)
            resultPanel.SetActive(true);
        RefreshInstructions();
        SetProvocationLine();
        if (resultTitleText != null)
            resultTitleText.text = GameTitle;
        if (resultBodyText != null)
            resultBodyText.text = GetControlInstruction() + "\n\n" + MinigameInputLabels.StartPrompt();
        SetActionButtonLabel(MinigameInputLabels.StartLabel);
    }

    private void RefreshInstructions()
    {
        if (titleText != null)
            titleText.text = GameTitle;
        if (subtitleText != null)
            subtitleText.text = usesFilipino ? "Huwag magpadala sa pang-uudyok ni Padre Damaso" : "Resist Fray Damaso's provocation";
        if (speakerNameText != null)
            speakerNameText.text = usesFilipino ? "PADRE DAMASO" : "FRAY DAMASO";
        if (ibarraStateText != null)
            ibarraStateText.text = usesFilipino ? "IBARRA  •  MANATILING MAHINAHON" : "IBARRA  •  REMAIN CALM";
        if (instructionText != null)
            instructionText.text = usesFilipino
                ? "DIINAN para TUMAAS  •  BITAWAN para BUMABA"
                : "HOLD to RISE  •  RELEASE to FALL";
        if (feedbackText != null)
            feedbackText.text = usesFilipino ? "Itapat ang bar sa gintong smiley." : "Keep the gold smiley inside the bar.";
    }

    private string GetControlInstruction()
    {
        return (usesFilipino, MinigameInputLabels.UsesTouch) switch
        {
            (true, true) => "Diinan ang asul na smiley para tumaas ang bar. Bitawan para bumaba. Panatilihin sa loob ng bar ang gintong smiley.",
            (true, false) => "Diinan ang Space, W, o ↑ para tumaas ang bar. Bitawan para bumaba. Panatilihin sa loob ng bar ang gintong smiley.",
            (false, true) => "Hold the blue smiley button to raise the bar. Keep the gold smiley inside it.",
            _ => "Hold Space, W, or Up Arrow to raise the bar. Keep the gold smiley inside it."
        };
    }

    private void ReturnToConversation()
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
}
