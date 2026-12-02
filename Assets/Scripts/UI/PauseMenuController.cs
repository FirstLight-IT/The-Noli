using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PauseMenuController : MonoBehaviour
{
    private const string DefaultMainMenuScene = "MainMenu";

    public static bool IsPaused { get; private set; }

    [Header("Pages")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private GameObject pausePage;
    [SerializeField] private GameObject confirmationPage;

    [Header("Pause Page")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button returnToMainMenuButton;
    [SerializeField] private Button quitGameButton;
    [SerializeField] private AudioSettingsPanelController audioSettingsPanel;

    [Header("Confirmation Page")]
    [SerializeField] private TMP_Text confirmationTitleText;
    [SerializeField] private TMP_Text confirmationMessageText;
    [SerializeField] private TMP_Text confirmButtonText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = DefaultMainMenuScene;

    private bool awaitingQuitConfirmation;
    private float previousTimeScale = 1f;
    private bool isBusy;
    private bool isLeavingScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsPaused = false;
    }

    private void Awake()
    {
        BindButton(resumeButton, Resume);
        BindButton(returnToMainMenuButton, SaveAndReturnToMainMenu);
        BindButton(quitGameButton, RequestQuitGame);
        BindButton(confirmButton, ConfirmPendingAction);
        BindButton(cancelButton, CancelConfirmation);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void Update()
    {
        if (MinigameTransitionController.IsTransitionActive)
            return;

        bool pausePressed = Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                            Gamepad.current?.startButton.wasPressedThisFrame == true;

        if (!pausePressed || isBusy)
            return;

        if (IsPaused)
        {
            if (audioSettingsPanel != null && audioSettingsPanel.IsOpen)
                audioSettingsPanel.Close();
            else if (awaitingQuitConfirmation)
                CancelConfirmation();
            else
                Resume();

            return;
        }

        if (InventoryController.CloseIfOpen())
            return;

        Open();
    }

    public void Open()
    {
        if (IsPaused || isBusy || MinigameTransitionController.IsTransitionActive ||
            ScreenFade.IsTransitioning ||
            ChapterController.IsChapterOpening || SaveGameManager.CurrentData == null)
        {
            return;
        }

        if (!TryValidate(out string error))
        {
            Debug.LogError(error, this);
            return;
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        IsPaused = true;
        SaveGameManager.SetManualPause(true);
        awaitingQuitConfirmation = false;
        isLeavingScene = false;
        audioSettingsPanel?.Close();
        SetStatus(string.Empty);
        ShowPausePage();
        SetButtonsInteractable(true);
        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();
    }

    public void Resume()
    {
        if (!IsPaused || isBusy)
            return;

        awaitingQuitConfirmation = false;
        panelRoot.SetActive(false);
        RestoreGameplayTime();
    }

    public void SaveAndReturnToMainMenu()
    {
        if (!CanUseMenu())
            return;

        BeginBusyState("Saving...");

        if (!SaveGameManager.SaveImmediately("ReturnToMainMenu", out string error))
        {
            EndBusyState(error);
            return;
        }

        BeginSceneExit(mainMenuSceneName);
    }

    public void RequestQuitGame()
    {
        if (!CanUseMenu())
            return;

        awaitingQuitConfirmation = true;
        confirmationTitleText.SetText("Quit Game?");
        confirmationMessageText.SetText(
            "Your current progress will be saved before the game closes.");
        confirmButtonText.SetText("Save and Quit");
        ShowConfirmationPage();
    }

    public void CancelConfirmation()
    {
        if (!IsPaused || isBusy)
            return;

        awaitingQuitConfirmation = false;
        SetStatus(string.Empty);
        ShowPausePage();
    }

    public void ConfirmPendingAction()
    {
        if (!CanUseMenu() || !awaitingQuitConfirmation)
            return;

        BeginBusyState("Saving...");
        SaveAndQuit();
    }

    private void SaveAndQuit()
    {
        if (!SaveGameManager.SaveImmediately("QuitGameRequested", out string error))
        {
            EndBusyState(error);
            return;
        }

        isLeavingScene = true;

        void QuitGame()
        {
            RestoreGameplayTime();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        if (ScreenFade.Instance == null ||
            !ScreenFade.Instance.BeginFadeOut(QuitGame, fadeAudio: true))
        {
            QuitGame();
        }
    }

    private void BeginSceneExit(string sceneName)
    {
        isLeavingScene = true;

        void LoadTargetScene()
        {
            RestoreGameplayTime();
            SceneManager.LoadScene(sceneName);
        }

        if (ScreenFade.Instance == null ||
            !ScreenFade.Instance.BeginTransition(LoadTargetScene, fadeAudio: true))
        {
            LoadTargetScene();
        }
    }

    private void BeginBusyState(string status)
    {
        isBusy = true;
        SetButtonsInteractable(false);
        SetStatus(status);
    }

    private void EndBusyState(string error)
    {
        isBusy = false;
        awaitingQuitConfirmation = false;
        SetButtonsInteractable(true);
        SetStatus(error);
        ShowPausePage();
    }

    private void RestoreGameplayTime()
    {
        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        SaveGameManager.SetManualPause(false);
        IsPaused = false;
    }

    private void ShowPausePage()
    {
        pausePage.SetActive(true);
        confirmationPage.SetActive(false);
    }

    private void ShowConfirmationPage()
    {
        pausePage.SetActive(false);
        confirmationPage.SetActive(true);
    }

    private void SetStatus(string status)
    {
        if (statusText != null)
            statusText.SetText(status ?? string.Empty);
    }

    private void SetButtonsInteractable(bool interactable)
    {
        resumeButton.interactable = interactable;
        returnToMainMenuButton.interactable = interactable;
        quitGameButton.interactable = interactable;
        confirmButton.interactable = interactable;
        cancelButton.interactable = interactable;
    }

    private bool CanUseMenu()
    {
        return IsPaused && !isBusy && !isLeavingScene;
    }

    private bool TryValidate(out string error)
    {
        if (panelRoot == null || pausePage == null || confirmationPage == null ||
            resumeButton == null ||
            returnToMainMenuButton == null || quitGameButton == null ||
            confirmationTitleText == null || confirmationMessageText == null ||
            confirmButtonText == null || confirmButton == null || cancelButton == null)
        {
            error = "Pause Menu Controller has unassigned UI references.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            error = "Pause Menu Controller needs a valid Main Menu scene name.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private void OnDisable()
    {
        if (IsPaused && !isLeavingScene)
            RestoreGameplayTime();
    }
}
