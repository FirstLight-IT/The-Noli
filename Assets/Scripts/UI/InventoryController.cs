using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryController : MonoBehaviour
{
    public static InventoryController Instance { get; private set; }
    public static bool IsJournalOpen { get; private set; }

    [SerializeField] GameObject menuCanvas;

    [Header("Journal Instructions")]
    [SerializeField] private TMP_Text controlsGuideText;
    [SerializeField] private TMP_Text journalGuideText;
    [SerializeField] private TMP_Text profileSelectionPrompt;
    [SerializeField] private TMP_Text glossarySelectionPrompt;
    [SerializeField] private TMP_Text artifactSelectionPrompt;

    private const string KeyboardGuideEnglish =
        "<size=150%><b>Keyboard Controls</b></size>\n\n" +
        "<b>Move</b>\nWASD or arrow keys\n\n" +
        "<b>Interact</b>\nPress E near a character or object.\n\n" +
        "<b>Open or close the journal</b>\nPress Tab or I. Use X to close it.";

    private const string KeyboardGuideFilipino =
        "<size=150%><b>Mga Kontrol sa Keyboard</b></size>\n\n" +
        "<b>Gumalaw</b>\nGamitin ang WASD o mga arrow key.\n\n" +
        "<b>Makipag-ugnayan</b>\nPindutin ang E kapag malapit ka sa tauhan o bagay.\n\n" +
        "<b>Buksan o isara ang journal</b>\nPindutin ang Tab o I. Maaari ring pindutin ang X para isara ito.";

    private const string TouchGuideEnglish =
        "<size=150%><b>Touch Controls</b></size>\n\n" +
        "<b>Move</b>\nDrag the on-screen joystick.\n\n" +
        "<b>Interact</b>\nTap A near a character or object.\n\n" +
        "<b>Open or close the journal</b>\nTap B. You can also tap X to close it.";

    private const string TouchGuideFilipino =
        "<size=150%><b>Mga Kontrol sa Mobile</b></size>\n\n" +
        "<b>Gumalaw</b>\nIgalaw ang joystick sa screen.\n\n" +
        "<b>Makipag-ugnayan</b>\nPindutin ang A kapag malapit ka sa tauhan o bagay.\n\n" +
        "<b>Buksan o isara ang journal</b>\nPindutin ang B. Maaari ring pindutin ang X para isara ito.";

    private const string JournalGuideEnglish =
        "<size=150%><b>Using the Journal</b></size>\n\n" +
        "<b>Missions</b>\nCheck your current and completed missions.\n\n" +
        "<b>Artifacts</b>\nRead about artifacts you have discovered.\n\n" +
        "<b>Profiles</b>\nLearn about characters you have met.\n\n" +
        "<b>Glossary</b>\nLook up unfamiliar words.";

    private const string JournalGuideFilipino =
        "<size=150%><b>Paggamit ng Journal</b></size>\n\n" +
        "<b>Missions</b>\nTingnan ang mga kasalukuyan at natapos mong misyon.\n\n" +
        "<b>Artifacts</b>\nBasahin ang tungkol sa mga artifact na natuklasan mo.\n\n" +
        "<b>Profiles</b>\nMagbasa tungkol sa mga tauhang nakilala mo.\n\n" +
        "<b>Glossary</b>\nHanapin ang kahulugan ng mga salitang bago sa iyo.";

    private void Awake()
    {
        Instance = this;
    }
   
    void Start()
    {
        menuCanvas.SetActive(false);
        IsJournalOpen = false;
    }

    //toggle for the journal using Tab or I key. 
    public void toggleJournal(InputAction.CallbackContext context)
    {
        if (!context.performed || PauseMenuController.IsPaused ||
            GuestArrivalMissionStep.IsArrivalPlaying ||
            ChapterController.IsChapterOpening || IsAnyDialogueActive())
            return;

        IsJournalOpen = !IsJournalOpen;
        if (IsJournalOpen)
            RefreshInstructions();
        menuCanvas.SetActive(IsJournalOpen);
    }

    private void RefreshInstructions()
    {
        bool filipino = GameLanguage.IsFilipino;
        if (controlsGuideText != null)
        {
            controlsGuideText.text = (filipino, UnityEngine.Device.Application.isMobilePlatform) switch
            {
                (true, true) => TouchGuideFilipino,
                (true, false) => KeyboardGuideFilipino,
                (false, true) => TouchGuideEnglish,
                _ => KeyboardGuideEnglish
            };
        }

        if (journalGuideText != null)
            journalGuideText.text = filipino ? JournalGuideFilipino : JournalGuideEnglish;
        if (profileSelectionPrompt != null)
            profileSelectionPrompt.text = filipino ? "Pumili ng Profile ng Tauhan" : "Select a Character Profile";
        if (glossarySelectionPrompt != null)
            glossarySelectionPrompt.text = filipino ? "Pumili ng Salita sa Glosaryo" : "Select a Glossary Term";
        if (artifactSelectionPrompt != null)
            artifactSelectionPrompt.text = filipino ? "Pumili ng Artifact" : "Select an Artifact";
    }

    private static bool IsAnyDialogueActive()
    {
        return (NarrationController.Instance != null && NarrationController.Instance.IsNarrationActive) ||
               (DialogueController.Instance != null && DialogueController.Instance.IsDialogueActive) ||
               (ArtifactDialogueController.Instance != null && ArtifactDialogueController.Instance.IsDialogueActive);
    }

    public void exitJournal()
    {
        IsJournalOpen = false;
        menuCanvas.SetActive(false);
    }

    public static bool CloseIfOpen()
    {
        if (!IsJournalOpen || Instance == null)
            return false;

        Instance.exitJournal();
        return true;
    }

    void OnDisable()
    {
        IsJournalOpen = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


}
