using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles actions available from the main menu.
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    private const string MansionSceneName = "Mansion";
    private const float LoadingLogoDegreesPerSecond = 120f;
    private const float MinimumLoadingLogoTimeOnBlack = 0.25f;
    private const float MaxLoadingLogoFrameTime = 1f / 30f;

    [SerializeField] private Button newGameButton;
    [SerializeField] private Button loadGameButton;
    [SerializeField] private ChapterSelectionMenuController chapterSelectionMenuController;
    [SerializeField] private string newGameChapterId = "chapter_1";
    [SerializeField] private RectTransform loadingLogo;

    private static bool openChapterSelectionOnLoad;
    private bool isLoading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetChapterSelectionRequest()
    {
        openChapterSelectionOnLoad = false;
    }

    public static void RequestChapterSelectionOnLoad()
    {
        openChapterSelectionOnLoad = true;
    }

    private void Start()
    {
        InstallButtonFeedback();
        PlayerSession.Changed += RefreshButtons;

        bool showChapterSelection = openChapterSelectionOnLoad;
        openChapterSelectionOnLoad = false;
        if ((!showChapterSelection || !TryShowCompletedSaveChapterSelection()) &&
            !SaveGameManager.UseNormalSaveScope(out string error))
        {
            Debug.LogError(error, this);
        }

        RefreshButtons();
    }

    private bool TryShowCompletedSaveChapterSelection()
    {
        if (chapterSelectionMenuController == null)
        {
            Debug.LogError("The Chapter Selection Menu Controller is not assigned.", this);
            return false;
        }

        string error;
        bool shown = SaveGameManager.IsUsingClassroomSave
            ? chapterSelectionMenuController.ShowForCurrentClassroom(ReturnFromClassroomChapterSelection, out error)
            : chapterSelectionMenuController.ShowForSlot(SaveGameManager.ActiveSlotNumber, null, out error);

        if (!shown)
            Debug.LogError($"Chapter selection failed: {error}", this);

        return shown;
    }

    private void InstallButtonFeedback()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        Button[] buttons = canvas != null
            ? canvas.GetComponentsInChildren<Button>(true)
            : System.Array.Empty<Button>();

        foreach (Button button in buttons)
        {
            if (button != null &&
                IsAnimatedMainMenuButton(button.name) &&
                button.GetComponent<UIButtonScaleFeedback>() == null)
            {
                button.gameObject.AddComponent<UIButtonScaleFeedback>();
            }
        }
    }

    private static bool IsAnimatedMainMenuButton(string objectName)
    {
        return objectName == "New Game Button" ||
               objectName == "Load Game Button" ||
               objectName == "Settings Button" ||
               objectName == "Account Button" ||
               objectName == "Classrooms Button" ||
               objectName == "Audio Settings Button";
    }

    private void OnDestroy()
    {
        PlayerSession.Changed -= RefreshButtons;
    }

    /// <summary>
    /// Starts a new game by transitioning from the main menu to the Mansion scene.
    /// Assign this method to the New Game button's On Click event.
    /// </summary>
    public void StartNewGame()
    {
        if (isLoading)
            return;

        isLoading = true;

        SetButtonsInteractable(false);

        if (!SaveGameManager.UseNormalSaveScope(out string scopeError))
        {
            Debug.LogError(scopeError, this);
            isLoading = false;
            RefreshButtons();
            return;
        }

        if (!SaveGameManager.BeginNewGame(newGameChapterId))
        {
            Debug.LogError("New Game could not create its initial autosave.", this);
            isLoading = false;
            RefreshButtons();
            return;
        }

        ChapterController.RequestChapter(newGameChapterId);
        BeginMansionTransition();
    }

    /// <summary>
    /// Starts a new game in an empty normal-game save slot.
    /// SaveSlotMenuController calls this after the player chooses a slot.
    /// </summary>
    public void StartNewGameInSlot(int slotNumber)
    {
        TryStartNewGameInSlot(slotNumber);
    }

    public bool TryStartNewGameInSlot(int slotNumber)
    {
        if (isLoading)
            return false;

        isLoading = true;
        SetButtonsInteractable(false);

        if (!SaveGameManager.UseNormalSaveScope(out string scopeError))
        {
            Debug.LogError(scopeError, this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        if (!SaveGameManager.BeginNewGameInSlot(
                slotNumber,
                newGameChapterId,
                out string error))
        {
            Debug.LogError($"New Game failed: {error}", this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        ChapterController.RequestChapter(newGameChapterId);
        BeginMansionTransition();
        return true;
    }

    /// <summary>
    /// Continues from the single autosave slot. Assign this method to the
    /// Load Game button's On Click event.
    /// </summary>
    public void LoadGame()
    {
        LoadGameFromSlot(SaveGameManager.ActiveSlotNumber);
    }

    /// <summary>
    /// Loads the selected normal-game save slot and continues from its latest
    /// gameplay or quiz checkpoint.
    /// </summary>
    public void LoadGameFromSlot(int slotNumber)
    {
        TryLoadGameFromSlot(slotNumber);
    }

    public bool TryLoadGameFromSlot(int slotNumber)
    {
        if (isLoading)
            return false;

        isLoading = true;
        SetButtonsInteractable(false);

        if (!SaveGameManager.UseNormalSaveScope(out string scopeError))
        {
            Debug.LogError(scopeError, this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        if (!SaveGameManager.TryLoadSlot(slotNumber, out string error))
        {
            Debug.LogError($"Load Game failed: {error}", this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        GameSaveData saveData = SaveGameManager.CurrentData;
        ChapterController.RequestChapter(saveData.activeChapterId);
        BeginSceneTransition(SaveGameManager.GetContinueSceneName());
        return true;
    }

    public bool TryPlayClassroom(string roomId)
    {
        if (isLoading)
            return false;

        isLoading = true;
        SetButtonsInteractable(false);
        if (!SaveGameManager.TryOpenClassroomSave(
                roomId, newGameChapterId, out bool createdNewSave, out string error))
        {
            Debug.LogError($"Classroom game failed: {error}", this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        if (createdNewSave)
        {
            ChapterController.RequestChapter(SaveGameManager.CurrentData.activeChapterId);
            BeginMansionTransition();
            return true;
        }

        isLoading = false;
        RefreshButtons();
        if (chapterSelectionMenuController == null ||
            !chapterSelectionMenuController.ShowForCurrentClassroom(
                ReturnFromClassroomChapterSelection,
                out error))
        {
            Debug.LogError(
                $"Classroom chapter selection failed: {error}",
                this);
            ReturnFromClassroomChapterSelection();
            return false;
        }

        return true;
    }

    private void ReturnFromClassroomChapterSelection()
    {
        isLoading = false;
        if (!SaveGameManager.UseNormalSaveScope(out string error))
            Debug.LogError(error, this);
        RefreshButtons();
    }

    public bool TryContinueChapter(ChapterDataSO chapter)
    {
        if (!CanOpenChapter(chapter))
            return false;

        isLoading = true;
        SetButtonsInteractable(false);

        if (!SaveGameManager.SelectChapterForContinue(chapter.ChapterId, out string error))
        {
            Debug.LogError($"Continue Chapter failed: {error}", this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        ChapterController.RequestChapter(chapter.ChapterId);
        BeginSceneTransition(SaveGameManager.GetContinueSceneName());
        return true;
    }

    public bool TryStartChapter(ChapterDataSO chapter, bool replayCompletedChapter)
    {
        if (!CanOpenChapter(chapter))
            return false;

        isLoading = true;
        SetButtonsInteractable(false);

        if (!SaveGameManager.StartChapter(
                chapter.ChapterId,
                replayCompletedChapter,
                out string error))
        {
            Debug.LogError($"Start Chapter failed: {error}", this);
            isLoading = false;
            RefreshButtons();
            return false;
        }

        ChapterController.RequestChapter(chapter.ChapterId);
        BeginMansionTransition();
        return true;
    }

    private void BeginMansionTransition()
    {
        BeginSceneTransition(MansionSceneName);
    }

    private void BeginSceneTransition(string sceneName)
    {
        if (sceneName == MansionSceneName)
        {
            StartCoroutine(LoadMansion());
            return;
        }

        void LoadTargetScene() => LoadScene(sceneName);

        if (ScreenFade.Instance == null ||
            !ScreenFade.Instance.BeginTransition(LoadTargetScene))
        {
            LoadTargetScene();
        }
    }

    private IEnumerator LoadMansion()
    {
        ScreenFade fade = ScreenFade.Instance;
        bool fadeReachedBlack = false;
        if (fade == null || !fade.BeginFadeOut(() => fadeReachedBlack = true))
        {
            fade = null;
            fadeReachedBlack = true;
        }

        if (loadingLogo != null)
        {
            loadingLogo.localRotation = Quaternion.identity;
            loadingLogo.gameObject.SetActive(true);
        }

        // Show real movement on black before the scene load can stall the frame.
        float timeOnBlack = 0f;
        while (!fadeReachedBlack ||
               (fade != null && loadingLogo != null && timeOnBlack < MinimumLoadingLogoTimeOnBlack))
        {
            yield return null;
            float frameTime = Mathf.Min(Time.unscaledDeltaTime, MaxLoadingLogoFrameTime);
            RotateLoadingLogo(frameTime);
            if (fadeReachedBlack)
                timeOnBlack += frameTime;
        }

        yield return null;
        ClearEditorSelection();
        AsyncOperation loadOperation = null;
        try
        {
            loadOperation = SceneManager.LoadSceneAsync(MansionSceneName);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception, this);
        }

        if (loadOperation == null)
        {
            if (loadingLogo != null)
                loadingLogo.gameObject.SetActive(false);
            if (fade != null)
                fade.BeginFadeIn();

            isLoading = false;
            RefreshButtons();
            yield break;
        }

        while (!loadOperation.isDone)
        {
            // Keep a loading hitch from turning into a jump in the logo's rotation.
            RotateLoadingLogo(Mathf.Min(Time.unscaledDeltaTime, MaxLoadingLogoFrameTime));
            yield return null;
        }
    }

    private void RotateLoadingLogo(float frameTime)
    {
        if (loadingLogo != null)
            loadingLogo.Rotate(0f, 0f, -LoadingLogoDegreesPerSecond * frameTime);
    }

    public void RefreshButtons()
    {
        if (newGameButton != null)
            newGameButton.interactable = !isLoading;

        if (loadGameButton != null)
            loadGameButton.interactable = !isLoading && SaveGameManager.HasAnySaveSlot();
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (newGameButton != null)
            newGameButton.interactable = interactable;

        if (loadGameButton != null)
            loadGameButton.interactable = interactable;
    }

    private bool CanOpenChapter(ChapterDataSO chapter)
    {
        if (isLoading)
            return false;

        if (chapter == null)
        {
            Debug.LogError("A chapter definition is required.", this);
            return false;
        }

        if (!chapter.ContentAvailable)
        {
            Debug.LogWarning(
                $"{chapter.ChapterLabel} cannot open because its content is not available yet.",
                this);
            return false;
        }

        return true;
    }

    private static void LoadScene(string sceneName)
    {
        ClearEditorSelection();
        SceneManager.LoadScene(sceneName);
    }

    private static void ClearEditorSelection()
    {
#if UNITY_EDITOR
        // Unity's UGUI layout preview can retain the selected menu object after
        // its scene is unloaded, producing an editor-only MissingReferenceException.
        UnityEditor.Selection.activeObject = null;
#endif
    }
}
