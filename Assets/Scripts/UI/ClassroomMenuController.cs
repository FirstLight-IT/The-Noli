using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ClassroomMenuController : MonoBehaviour
{
    [SerializeField] private MainMenuController mainMenuController;
    [SerializeField] private Button classroomButton;
    [SerializeField] private GameObject classroomPanel;
    [SerializeField] private GameObject playerOptionsRoot;
    [SerializeField] private GameObject teacherOptionsRoot;
    [SerializeField] private Button joinClassroomButton;
    [SerializeField] private Button myClassroomsButton;
    [SerializeField] private GameObject joinClassroomRoot;
    [SerializeField] private TMP_InputField classroomCodeInput;
    [SerializeField] private Button submitJoinClassroomButton;
    [SerializeField] private Button joinClassroomBackButton;
    [SerializeField] private GameObject myClassroomsRoot;
    [SerializeField] private Transform joinedClassroomCardsRoot;
    [SerializeField] private TMP_Text joinedClassroomText;
    [SerializeField] private Button previousJoinedClassroomButton;
    [SerializeField] private Button nextJoinedClassroomButton;
    [SerializeField] private Button refreshJoinedClassroomsButton;
    [SerializeField] private Button playJoinedClassroomButton;
    [SerializeField] private Button leaveJoinedClassroomButton;
    [SerializeField] private Button myClassroomsBackButton;
    [SerializeField] private Button createClassroomButton;
    [SerializeField] private Button manageClassroomsButton;
    [SerializeField] private GameObject createClassroomRoot;
    [SerializeField] private TMP_InputField classroomNameInput;
    [SerializeField] private Button submitCreateClassroomButton;
    [SerializeField] private Button createClassroomBackButton;
    [SerializeField] private GameObject manageClassroomsRoot;
    [SerializeField] private Transform managedClassroomCardsRoot;
    [SerializeField] private TMP_Text managedClassroomText;
    [SerializeField] private Button previousClassroomButton;
    [SerializeField] private Button nextClassroomButton;
    [SerializeField] private Button refreshClassroomsButton;
    [SerializeField] private Button toggleClassroomStatusButton;
    [SerializeField] private Button manageClassroomsBackButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text statusText;

    private bool isBusy;
    private readonly List<ClassroomSummary> teacherClassrooms = new();
    private int selectedClassroomIndex;
    private readonly List<ClassroomMembership> playerClassrooms = new();
    private int selectedPlayerClassroomIndex;
    private string playerClassroomNoticeRoomId = string.Empty;
    private string playerClassroomNotice = string.Empty;
    private bool leaveConfirmationPending;
    private string deleteConfirmationRoomId = string.Empty;
    private bool isReconciling;
    private bool wasInternetReachable;
    private float nextConnectivityCheckTime;
    private void Awake()
    {
        classroomButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        joinClassroomButton.onClick.AddListener(ShowJoinPage);
        myClassroomsButton.onClick.AddListener(ShowMyClassroomsPage);
        submitJoinClassroomButton.onClick.AddListener(JoinClassroom);
        joinClassroomBackButton.onClick.AddListener(ShowPlayerOptions);
        previousJoinedClassroomButton.onClick.AddListener(ShowPreviousJoinedClassroom);
        nextJoinedClassroomButton.onClick.AddListener(ShowNextJoinedClassroom);
        refreshJoinedClassroomsButton.onClick.AddListener(RefreshPlayerClassrooms);
        playJoinedClassroomButton.onClick.AddListener(PlayJoinedClassroom);
        leaveJoinedClassroomButton.onClick.AddListener(LeaveJoinedClassroom);
        myClassroomsBackButton.onClick.AddListener(ShowPlayerOptions);
        createClassroomButton.onClick.AddListener(ShowCreatePage);
        manageClassroomsButton.onClick.AddListener(ShowManagePage);
        submitCreateClassroomButton.onClick.AddListener(CreateClassroom);
        createClassroomBackButton.onClick.AddListener(ShowTeacherOptions);
        previousClassroomButton.onClick.AddListener(ShowPreviousClassroom);
        nextClassroomButton.onClick.AddListener(ShowNextClassroom);
        refreshClassroomsButton.onClick.AddListener(RefreshTeacherClassrooms);
        toggleClassroomStatusButton.onClick.AddListener(ToggleClassroomStatus);
        manageClassroomsBackButton.onClick.AddListener(ShowTeacherOptions);
        ConfigurePageHeaderAndFooter(
            myClassroomsRoot,
            "My Classrooms Title",
            joinedClassroomCardsRoot,
            joinedClassroomText,
            refreshJoinedClassroomsButton,
            myClassroomsBackButton);
        ConfigurePageHeaderAndFooter(
            manageClassroomsRoot,
            "Manage Classrooms Title",
            managedClassroomCardsRoot,
            managedClassroomText,
            refreshClassroomsButton,
            manageClassroomsBackButton);
        classroomPanel.SetActive(false);
    }

    private void OnEnable()
    {
        PlayerSession.Changed += Refresh;
        PlayerSession.ProfileChanged += Refresh;
        Refresh();
        wasInternetReachable = Application.internetReachability !=
                               NetworkReachability.NotReachable;
        if (wasInternetReachable && PlayerSession.EffectiveRole == AccountRole.Player)
            ReconcilePlayerClassrooms();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextConnectivityCheckTime)
            return;

        nextConnectivityCheckTime = Time.unscaledTime + 3f;
        bool isReachable = Application.internetReachability !=
                           NetworkReachability.NotReachable;
        if (isReachable && !wasInternetReachable &&
            PlayerSession.EffectiveRole == AccountRole.Player)
            ReconcilePlayerClassrooms();
        wasInternetReachable = isReachable;
    }

    private void OnDisable()
    {
        PlayerSession.Changed -= Refresh;
        PlayerSession.ProfileChanged -= Refresh;
    }

    private void OnDestroy()
    {
        classroomButton.onClick.RemoveListener(Open);
        closeButton.onClick.RemoveListener(Close);
        joinClassroomButton.onClick.RemoveListener(ShowJoinPage);
        myClassroomsButton.onClick.RemoveListener(ShowMyClassroomsPage);
        submitJoinClassroomButton.onClick.RemoveListener(JoinClassroom);
        joinClassroomBackButton.onClick.RemoveListener(ShowPlayerOptions);
        previousJoinedClassroomButton.onClick.RemoveListener(ShowPreviousJoinedClassroom);
        nextJoinedClassroomButton.onClick.RemoveListener(ShowNextJoinedClassroom);
        refreshJoinedClassroomsButton.onClick.RemoveListener(RefreshPlayerClassrooms);
        playJoinedClassroomButton.onClick.RemoveListener(PlayJoinedClassroom);
        leaveJoinedClassroomButton.onClick.RemoveListener(LeaveJoinedClassroom);
        myClassroomsBackButton.onClick.RemoveListener(ShowPlayerOptions);
        createClassroomButton.onClick.RemoveListener(ShowCreatePage);
        manageClassroomsButton.onClick.RemoveListener(ShowManagePage);
        submitCreateClassroomButton.onClick.RemoveListener(CreateClassroom);
        createClassroomBackButton.onClick.RemoveListener(ShowTeacherOptions);
        previousClassroomButton.onClick.RemoveListener(ShowPreviousClassroom);
        nextClassroomButton.onClick.RemoveListener(ShowNextClassroom);
        refreshClassroomsButton.onClick.RemoveListener(RefreshTeacherClassrooms);
        toggleClassroomStatusButton.onClick.RemoveListener(ToggleClassroomStatus);
        manageClassroomsBackButton.onClick.RemoveListener(ShowTeacherOptions);
    }

    private void Refresh()
    {
        bool canSeeClassrooms = PlayerSession.IsSignedIn &&
                                 PlayerSession.EffectiveRole != AccountRole.Librarian;
        classroomButton.gameObject.SetActive(canSeeClassrooms);

        if (!canSeeClassrooms)
        {
            classroomPanel.SetActive(false);
            return;
        }

        bool isTeacher = PlayerSession.EffectiveRole == AccountRole.Teacher;
        playerOptionsRoot.SetActive(!isTeacher);
        teacherOptionsRoot.SetActive(isTeacher);
        joinClassroomRoot.SetActive(false);
        myClassroomsRoot.SetActive(false);
        createClassroomRoot.SetActive(false);
        manageClassroomsRoot.SetActive(false);
    }

    private void Open()
    {
        Refresh();
        statusText.SetText(PlayerSession.EffectiveRole == AccountRole.Teacher
            ? "Create or manage your classrooms."
            : "Join a classroom or continue a classroom save.");
        classroomPanel.SetActive(true);
    }

    private void Close()
    {
        classroomPanel.SetActive(false);
    }

    private void ShowJoinPage()
    {
        playerOptionsRoot.SetActive(false);
        joinClassroomRoot.SetActive(true);
        classroomCodeInput.text = string.Empty;
        statusText.SetText("Enter the six-character classroom code.");
        classroomCodeInput.ActivateInputField();
    }

    private void ShowPlayerOptions()
    {
        if (isBusy)
            return;

        ResetLeaveConfirmation();
        joinClassroomRoot.SetActive(false);
        myClassroomsRoot.SetActive(false);
        classroomPanel.SetActive(true);
        playerOptionsRoot.SetActive(true);
        statusText.SetText("Join a classroom or continue a classroom save.");
    }

    private async void JoinClassroom()
    {
        if (isBusy)
            return;

        isBusy = true;
        SetInteractable(false);
        statusText.SetText("Joining classroom...");

        try
        {
            ClassroomMembership membership = await ClassroomService.JoinAsync(
                classroomCodeInput.text);
            classroomCodeInput.text = string.Empty;
            statusText.SetText(
                $"Joined {membership.roomName}.\nTeacher: {membership.teacherInGameName}");
        }
        catch (System.Exception exception)
        {
            statusText.SetText(ClassroomService.FormatServiceError(
                exception, "The classroom could not be joined."));
        }
        finally
        {
            isBusy = false;
            SetInteractable(true);
        }
    }

    private void ShowMyClassroomsPage()
    {
        classroomPanel.SetActive(false);
        playerOptionsRoot.SetActive(false);
        joinClassroomRoot.SetActive(false);
        myClassroomsRoot.SetActive(true);
        ResetLeaveConfirmation();
        RefreshPlayerClassrooms();
    }

    private async void RefreshPlayerClassrooms()
    {
        if (isBusy)
            return;

        isBusy = true;
        SetInteractable(false);
        playerClassroomNoticeRoomId = string.Empty;
        playerClassroomNotice = string.Empty;
        string loadingMessage = "Loading joined classrooms...";
        statusText.SetText(loadingMessage);
        SetFooterText(joinedClassroomText, loadingMessage);

        string footerMessage = string.Empty;
        try
        {
            IReadOnlyList<ClassroomMembership> memberships = await ClassroomService
                .GetPlayerClassroomsAsync();
            playerClassrooms.Clear();
            playerClassrooms.AddRange(memberships);
            selectedPlayerClassroomIndex = 0;
            footerMessage = playerClassrooms.Count == 0
                ? "You have not joined any classrooms yet."
                : $"{playerClassrooms.Count} joined classroom(s).";
            statusText.SetText(footerMessage);
        }
        catch (System.Exception exception)
        {
            playerClassrooms.Clear();
            selectedPlayerClassroomIndex = 0;
            footerMessage = ClassroomService.FormatServiceError(
                exception, "Joined classrooms could not be loaded.");
            statusText.SetText(footerMessage);
        }
        finally
        {
            isBusy = false;
            SetInteractable(true);
            RenderJoinedClassroomCards();
            RenderJoinedClassroom(footerMessage);
        }
    }

    private void ShowPreviousJoinedClassroom()
    {
        ResetLeaveConfirmation();
        if (selectedPlayerClassroomIndex > 0)
            selectedPlayerClassroomIndex--;
        RenderJoinedClassroom();
    }

    private void ShowNextJoinedClassroom()
    {
        ResetLeaveConfirmation();
        if (selectedPlayerClassroomIndex + 1 < playerClassrooms.Count)
            selectedPlayerClassroomIndex++;
        RenderJoinedClassroom();
    }

    private void RenderJoinedClassroom(string footerOverride = null)
    {
        bool hasClassrooms = playerClassrooms.Count > 0;
        previousJoinedClassroomButton.interactable = !isBusy && hasClassrooms &&
            selectedPlayerClassroomIndex > 0;
        nextJoinedClassroomButton.interactable = !isBusy && hasClassrooms &&
            selectedPlayerClassroomIndex + 1 < playerClassrooms.Count;
        playJoinedClassroomButton.interactable = !isBusy && hasClassrooms;
        leaveJoinedClassroomButton.interactable = !isBusy && hasClassrooms;

        if (!string.IsNullOrWhiteSpace(footerOverride))
        {
            SetFooterText(joinedClassroomText, footerOverride);
            return;
        }

        if (!hasClassrooms)
        {
            SetFooterText(joinedClassroomText, ClassroomService.IsNoInternetConnection()
                ? ClassroomService.NoInternetConnectionMessage
                : "You have not joined any classrooms yet.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(playerClassroomNotice))
        {
            SetFooterText(joinedClassroomText, playerClassroomNotice);
            return;
        }

        SetFooterText(joinedClassroomText, $"{playerClassrooms.Count} joined classroom(s).");
    }

    private void RenderJoinedClassroomCards()
    {
        RebuildCards(joinedClassroomCardsRoot, playerClassrooms.Count, index =>
        {
            ClassroomMembership room = playerClassrooms[index];
            string details =
                $"Teacher: {room.teacherInGameName}\nStatus: {room.status}";
            if (room.roomId == playerClassroomNoticeRoomId &&
                !string.IsNullOrWhiteSpace(playerClassroomNotice))
                details += $"\n\n{playerClassroomNotice}";
            return (room.roomName,
                details);
        }, index =>
        {
            ResetLeaveConfirmation();
            selectedPlayerClassroomIndex = index;
            RenderJoinedClassroomCards();
            RenderJoinedClassroom();
        }, selectedPlayerClassroomIndex,
        Color.white,
        new Color(0.82f, 0.76f, 0.75f, 1f),
        _ => "Play",
        index =>
        {
            selectedPlayerClassroomIndex = index;
            PlayJoinedClassroom();
        },
        index => leaveConfirmationPending && index == selectedPlayerClassroomIndex
            ? "Confirm Leave"
            : "Leave",
        index =>
        {
            selectedPlayerClassroomIndex = index;
            LeaveJoinedClassroom();
        },
        SubmitJoinedClassroomAnalytics);
    }

    private async void SubmitJoinedClassroomAnalytics(int index)
    {
        if (isBusy || index < 0 || index >= playerClassrooms.Count)
            return;

        ClassroomMembership membership = playerClassrooms[index];
        ResetLeaveConfirmation();
        selectedPlayerClassroomIndex = index;
        isBusy = true;
        playerClassroomNoticeRoomId = membership.roomId;
        playerClassroomNotice = $"Submitting analytics to {membership.roomName}...";
        SetInteractable(false);
        RenderJoinedClassroomCards();

        try
        {
            ClassroomActionResponse response = await ClassroomProgressSyncService
                .SubmitSavedProgressAsync(membership.roomId);
            playerClassroomNotice = !response.success
                ? response.error
                : response.newlyUploadedChapters == 0
                    ? $"Analytics are already up to date for {membership.roomName}."
                    : $"Analytics submitted to {membership.roomName}.";
        }
        catch (System.Exception exception)
        {
            playerClassroomNotice = ClassroomService.FormatServiceError(
                exception, "Classroom analytics could not be submitted.");
        }
        finally
        {
            isBusy = false;
            SetInteractable(true);
            statusText.SetText(playerClassroomNotice);
            RenderJoinedClassroomCards();
            RenderJoinedClassroom();
        }
    }

    private async void PlayJoinedClassroom()
    {
        if (isBusy || selectedPlayerClassroomIndex < 0 ||
            selectedPlayerClassroomIndex >= playerClassrooms.Count)
            return;

        ClassroomMembership membership = playerClassrooms[selectedPlayerClassroomIndex];
        playerClassroomNoticeRoomId = membership.roomId;
        playerClassroomNotice = "Checking classroom access...";
        RenderJoinedClassroomCards();
        isBusy = true;
        SetInteractable(false);
        ClassroomAccessResponse access;
        try
        {
            access = await ClassroomService.ValidateAccessAsync(membership.roomId);
        }
        catch (System.Exception exception)
        {
            string error = ClassroomService.FormatServiceError(
                exception, "Classroom access could not be verified.");
            playerClassroomNotice = error;
            statusText.SetText(error);
            Debug.LogError($"Classroom access validation failed: {exception.Message}", this);
            isBusy = false;
            SetInteractable(true);
            RenderJoinedClassroomCards();
            RenderJoinedClassroom(error);
            return;
        }

        isBusy = false;
        SetInteractable(true);
        if (!access.success)
        {
            if (string.Equals(access.status, "Deleted",
                    System.StringComparison.Ordinal))
            {
                ClassroomLocalCache.TryDeleteRoomSave(membership.roomId, out _);
                ClassroomLocalCache.Remove(membership.roomId);
                playerClassrooms.RemoveAt(selectedPlayerClassroomIndex);
                selectedPlayerClassroomIndex = 0;
            }
            statusText.SetText(access.error);
            playerClassroomNotice = access.error;
            RenderJoinedClassroomCards();
            RenderJoinedClassroom();
            return;
        }

        playerClassroomNotice = string.Empty;
        statusText.SetText($"Opening {membership.roomName}...");
        if (!mainMenuController.TryPlayClassroom(membership.roomId))
        {
            playerClassroomNotice = "The classroom save could not be opened. Check the Console.";
            statusText.SetText("The classroom save could not be opened.");
            RenderJoinedClassroomCards();
        }
    }

    private async void LeaveJoinedClassroom()
    {
        if (isBusy || selectedPlayerClassroomIndex < 0 ||
            selectedPlayerClassroomIndex >= playerClassrooms.Count)
            return;

        ClassroomMembership membership = playerClassrooms[selectedPlayerClassroomIndex];
        if (!leaveConfirmationPending)
        {
            leaveConfirmationPending = true;
            SetButtonLabel(leaveJoinedClassroomButton, "Confirm Leave");
            statusText.SetText(
                $"Leave {membership.roomName}? Its local classroom save will be deleted. " +
                "Press Confirm Leave to continue.");
            RenderJoinedClassroomCards();
            return;
        }

        isBusy = true;
        SetInteractable(false);
        statusText.SetText($"Leaving {membership.roomName}...");
        SetFooterText(joinedClassroomText, $"Leaving {membership.roomName}...");
        string footerOverride = null;
        try
        {
            await ClassroomService.LeaveAsync(membership.roomId);
            playerClassrooms.RemoveAt(selectedPlayerClassroomIndex);
            selectedPlayerClassroomIndex = Mathf.Clamp(
                selectedPlayerClassroomIndex, 0, Mathf.Max(0, playerClassrooms.Count - 1));
            footerOverride = $"Left {membership.roomName}. Its local save was removed.";
            statusText.SetText(footerOverride);
        }
        catch (System.Exception exception)
        {
            footerOverride = ClassroomService.FormatServiceError(
                exception, "The classroom could not be left.");
            playerClassroomNotice = footerOverride;
            statusText.SetText(footerOverride);
        }
        finally
        {
            isBusy = false;
            ResetLeaveConfirmation();
            SetInteractable(true);
            RenderJoinedClassroomCards();
            RenderJoinedClassroom(footerOverride);
        }
    }

    private void ResetLeaveConfirmation()
    {
        leaveConfirmationPending = false;
        SetButtonLabel(leaveJoinedClassroomButton, "Leave Classroom");
    }

    private static void SetButtonLabel(Button button, string value)
    {
        TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
        if (label != null)
            label.SetText(value);
    }

    private void ShowCreatePage()
    {
        teacherOptionsRoot.SetActive(false);
        createClassroomRoot.SetActive(true);
        classroomNameInput.text = string.Empty;
        statusText.SetText("Enter a name for the new classroom.");
        classroomNameInput.ActivateInputField();
    }

    private void ShowTeacherOptions()
    {
        if (isBusy)
            return;

        createClassroomRoot.SetActive(false);
        manageClassroomsRoot.SetActive(false);
        classroomPanel.SetActive(true);
        joinClassroomRoot.SetActive(false);
        myClassroomsRoot.SetActive(false);
        teacherOptionsRoot.SetActive(true);
        statusText.SetText("Create or manage your classrooms.");
    }

    private async void CreateClassroom()
    {
        if (isBusy)
            return;

        isBusy = true;
        SetInteractable(false);
        statusText.SetText("Creating classroom...");

        ClassroomOperationResult result = await ClassroomService.CreateAsync(
            classroomNameInput.text);

        isBusy = false;
        SetInteractable(true);
        if (!result.Success)
        {
            statusText.SetText(result.Error);
            return;
        }

        classroomNameInput.text = string.Empty;
        ShowTeacherOptions();
        statusText.SetText(
            $"{result.Classroom.roomName} created.\nJoin code: {result.Classroom.joinCode}");
    }

    private void ShowManagePage()
    {
        classroomPanel.SetActive(false);
        teacherOptionsRoot.SetActive(false);
        createClassroomRoot.SetActive(false);
        manageClassroomsRoot.SetActive(true);
        RefreshTeacherClassrooms();
    }

    private async void RefreshTeacherClassrooms()
    {
        if (isBusy)
            return;

        isBusy = true;
        SetInteractable(false);
        deleteConfirmationRoomId = string.Empty;
        string loadingMessage = "Loading classrooms...";
        statusText.SetText(loadingMessage);
        SetFooterText(managedClassroomText, loadingMessage);

        TeacherClassroomListResult result = await ClassroomService
            .GetTeacherClassroomsAsync();

        isBusy = false;
        SetInteractable(true);
        teacherClassrooms.Clear();
        selectedClassroomIndex = 0;

        if (!result.Success)
        {
            string error = string.IsNullOrWhiteSpace(result.Error)
                ? "Classrooms could not be loaded."
                : result.Error;
            statusText.SetText(error);
            RenderManagedClassroom(error);
            return;
        }

        teacherClassrooms.AddRange(result.Classrooms);
        string summary = teacherClassrooms.Count == 0
            ? "You have not created any classrooms yet."
            : $"{teacherClassrooms.Count} classroom(s) found.";
        statusText.SetText(summary);
        RenderManagedClassroom(summary);
    }

    private void ShowPreviousClassroom()
    {
        if (selectedClassroomIndex > 0)
            selectedClassroomIndex--;
        RenderManagedClassroom();
    }

    private void ShowNextClassroom()
    {
        if (selectedClassroomIndex + 1 < teacherClassrooms.Count)
            selectedClassroomIndex++;
        RenderManagedClassroom();
    }

    private async void ToggleClassroomStatus()
    {
        if (isBusy || teacherClassrooms.Count == 0)
            return;

        ClassroomSummary room = teacherClassrooms[selectedClassroomIndex];
        if (!string.Equals(deleteConfirmationRoomId, room.roomId,
                System.StringComparison.Ordinal))
        {
            deleteConfirmationRoomId = room.roomId;
            string confirmMessage =
                $"Delete {room.roomName}? Press Confirm Delete to continue.";
            statusText.SetText(
                $"Delete {room.roomName}? Players will lose access when they next connect. " +
                "Press Confirm Delete to continue.");
            SetFooterText(managedClassroomText, confirmMessage);
            RenderManagedClassroomCards();
            return;
        }

        isBusy = true;
        SetInteractable(false);
        statusText.SetText("Deleting classroom...");
        SetFooterText(managedClassroomText, "Deleting classroom...");
        string footerOverride = null;
        try
        {
            room.status = await ClassroomService.SetClassroomStatusAsync(
                room.roomId, "Deleted");
            teacherClassrooms.RemoveAt(selectedClassroomIndex);
            selectedClassroomIndex = Mathf.Clamp(selectedClassroomIndex, 0,
                Mathf.Max(0, teacherClassrooms.Count - 1));
            footerOverride = "Classroom deleted. Its historical data was preserved.";
            statusText.SetText(footerOverride);
        }
        catch (System.Exception exception)
        {
            footerOverride = ClassroomService.FormatServiceError(
                exception, "The classroom could not be deleted.");
            statusText.SetText(footerOverride);
        }
        finally
        {
            isBusy = false;
            deleteConfirmationRoomId = string.Empty;
            SetInteractable(true);
            RenderManagedClassroom(footerOverride);
        }
    }

    private void RenderManagedClassroom(string footerOverride = null)
    {
        bool hasClassrooms = teacherClassrooms.Count > 0;
        previousClassroomButton.interactable = !isBusy && hasClassrooms &&
                                               selectedClassroomIndex > 0;
        nextClassroomButton.interactable = !isBusy && hasClassrooms &&
                                           selectedClassroomIndex + 1 < teacherClassrooms.Count;

        if (!hasClassrooms)
        {
            SetFooterText(managedClassroomText, !string.IsNullOrWhiteSpace(footerOverride)
                ? footerOverride
                : ClassroomService.IsNoInternetConnection()
                    ? ClassroomService.NoInternetConnectionMessage
                    : "You have not created any classrooms yet.");
            toggleClassroomStatusButton.interactable = false;
            RenderManagedClassroomCards();
            return;
        }

        SetFooterText(managedClassroomText, !string.IsNullOrWhiteSpace(footerOverride)
            ? footerOverride
            : $"{teacherClassrooms.Count} classroom(s).");
        toggleClassroomStatusButton.interactable = !isBusy;
        SetButtonLabel(toggleClassroomStatusButton,
            "Delete Classroom");
        RenderManagedClassroomCards();
    }

    private void RenderManagedClassroomCards()
    {
        RebuildCards(managedClassroomCardsRoot, teacherClassrooms.Count, index =>
        {
            ClassroomSummary room = teacherClassrooms[index];
            string details = $"Join code: {room.joinCode}\n" +
                             $"Status: {room.status}\n" +
                             $"Active students: {room.memberCount}";

            return (room.roomName, details);
        }, index =>
        {
            selectedClassroomIndex = index;
            RenderManagedClassroom();
        }, selectedClassroomIndex,
        Color.white,
        new Color(0.76f, 0.82f, 0.86f, 1f),
        _ => "Dashboard",
        index =>
        {
            selectedClassroomIndex = index;
            RenderManagedClassroomCards();
            OpenClassroomDashboard();
        },
        index => string.Equals(deleteConfirmationRoomId,
                    teacherClassrooms[index].roomId, System.StringComparison.Ordinal)
            ? "Confirm Delete"
            : "Delete",
        index =>
        {
            selectedClassroomIndex = index;
            ToggleClassroomStatus();
        });
    }

    private void OpenClassroomDashboard()
    {
        if (isBusy || teacherClassrooms.Count == 0 ||
            selectedClassroomIndex < 0 ||
            selectedClassroomIndex >= teacherClassrooms.Count)
            return;

        TeacherClassroomDashboardLaunchContext.Set(
            teacherClassrooms[selectedClassroomIndex]);
        SceneManager.LoadScene(TeacherClassroomDashboardLaunchContext.SceneName);
    }

    private async void ReconcilePlayerClassrooms()
    {
        if (isReconciling || !PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Player)
            return;

        isReconciling = true;
        try
        {
            IReadOnlyList<ClassroomMembership> memberships = await ClassroomService
                .GetPlayerClassroomsAsync();
            if (myClassroomsRoot != null && myClassroomsRoot.activeSelf)
            {
                playerClassrooms.Clear();
                playerClassrooms.AddRange(memberships);
                selectedPlayerClassroomIndex = 0;
                RenderJoinedClassroomCards();
                RenderJoinedClassroom();
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Classroom reconciliation failed: {exception.Message}");
        }
        finally
        {
            isReconciling = false;
        }
    }

    private void RebuildCards(
        Transform root,
        int count,
        System.Func<int, (string title, string details)> content,
        System.Action<int> select,
        int selectedIndex,
        Color selectedBackground,
        Color idleBackground,
        System.Func<int, string> primaryLabel,
        System.Action<int> primaryAction,
        System.Func<int, string> secondaryLabel,
        System.Action<int> secondaryAction,
        System.Action<int> analyticsAction = null)
    {
        if (root == null)
            return;

        for (int index = 0; index < root.childCount; index++)
        {
            GameObject card = root.GetChild(index).gameObject;
            bool visible = index < count;
            card.SetActive(visible);
            if (!visible)
                continue;

            int capturedIndex = index;
            (string title, string details) = content(index);
            Button cardButton = card.GetComponent<Button>();
            cardButton.interactable = !isBusy;
            Graphic background = cardButton.targetGraphic;
            if (background != null)
                background.color = index == selectedIndex
                    ? selectedBackground
                    : idleBackground;
            cardButton.onClick.RemoveAllListeners();
            cardButton.onClick.AddListener(() => select(capturedIndex));
            Transform textRoot = background != null ? background.transform : card.transform;
            TMP_Text[] texts = textRoot.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length > 0)
                texts[0].SetText(title);
            if (texts.Length > 1)
                texts[1].SetText(details);

            Button[] buttons = card.GetComponentsInChildren<Button>(true);
            BindCardAction(buttons, "Primary Action Button",
                () => primaryAction(capturedIndex), primaryLabel(index));
            BindCardAction(buttons, "Secondary Action Button",
                () => secondaryAction(capturedIndex), secondaryLabel(index));
            if (analyticsAction != null)
                BindCardAction(buttons, "Analytics Button", () => analyticsAction(capturedIndex));
        }
    }

    private void BindCardAction(
        Button[] buttons,
        string objectName,
        UnityEngine.Events.UnityAction action,
        string label = null)
    {
        Button button = System.Array.Find(
            buttons, candidate => candidate.gameObject.name == objectName);
        if (button == null)
            return;

        button.interactable = !isBusy;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
        if (label != null)
            SetButtonLabel(button, label);
    }

    private void SetInteractable(bool interactable)
    {
        classroomButton.interactable = interactable;
        joinClassroomButton.interactable = interactable;
        myClassroomsButton.interactable = interactable;
        createClassroomButton.interactable = interactable;
        manageClassroomsButton.interactable = interactable;
        submitCreateClassroomButton.interactable = interactable;
        createClassroomBackButton.interactable = interactable;
        previousClassroomButton.interactable = interactable;
        nextClassroomButton.interactable = interactable;
        refreshClassroomsButton.interactable = interactable;
        toggleClassroomStatusButton.interactable = interactable && teacherClassrooms.Count > 0;
        manageClassroomsBackButton.interactable = interactable;
        closeButton.interactable = interactable;
        classroomNameInput.interactable = interactable;
        classroomCodeInput.interactable = interactable;
        submitJoinClassroomButton.interactable = interactable;
        joinClassroomBackButton.interactable = interactable;
        previousJoinedClassroomButton.interactable = interactable;
        nextJoinedClassroomButton.interactable = interactable;
        refreshJoinedClassroomsButton.interactable = interactable;
        playJoinedClassroomButton.interactable = interactable && playerClassrooms.Count > 0;
        leaveJoinedClassroomButton.interactable = interactable && playerClassrooms.Count > 0;
        myClassroomsBackButton.interactable = interactable;
    }

    private static void ConfigurePageHeaderAndFooter(
        GameObject pageRoot,
        string titleObjectName,
        Transform cardsRoot,
        TMP_Text footerText,
        Button refreshButton,
        Button backButton)
    {
        if (pageRoot == null)
            return;

        Transform rootTransform = pageRoot.transform;
        if (rootTransform.Find("Header Row") != null)
        {
            if (footerText != null)
                footerText.gameObject.SetActive(true);
            return;
        }

        VerticalLayoutGroup rootLayout = pageRoot.GetComponent<VerticalLayoutGroup>();
        if (rootLayout != null)
        {
            rootLayout.padding = new RectOffset(80, 80, 32, 28);
            rootLayout.spacing = 16f;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;
        }

        Transform titleTransform = rootTransform.Find(titleObjectName);
        GameObject headerObject = new GameObject("Header Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        Transform headerTransform = headerObject.transform;
        headerTransform.SetParent(rootTransform, false);
        headerTransform.SetAsFirstSibling();

        HorizontalLayoutGroup headerLayout = headerObject.GetComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 12f;
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        LayoutElement headerElement = headerObject.GetComponent<LayoutElement>();
        headerElement.preferredHeight = 72f;
        headerElement.flexibleHeight = 0f;

        if (titleTransform != null)
        {
            titleTransform.SetParent(headerTransform, false);
            TMP_Text titleLabel = titleTransform.GetComponent<TMP_Text>();
            if (titleLabel != null)
                titleLabel.alignment = TextAlignmentOptions.MidlineLeft;
            LayoutElement titleElement = GetOrAddLayoutElement(titleTransform.gameObject);
            titleElement.preferredWidth = -1f;
            titleElement.preferredHeight = 64f;
            titleElement.flexibleWidth = 1f;
            titleElement.flexibleHeight = 0f;
        }

        ConfigureHeaderButton(refreshButton, headerTransform, 136f);
        ConfigureHeaderButton(backButton, headerTransform, 112f);

        if (cardsRoot != null)
        {
            LayoutElement cardsElement = GetOrAddLayoutElement(cardsRoot.gameObject);
            cardsElement.flexibleWidth = 1f;
            cardsElement.flexibleHeight = 1f;
        }

        if (footerText != null)
        {
            footerText.gameObject.SetActive(true);
            footerText.alignment = TextAlignmentOptions.Center;
            footerText.transform.SetAsLastSibling();
            LayoutElement footerElement = GetOrAddLayoutElement(footerText.gameObject);
            footerElement.preferredHeight = 56f;
            footerElement.flexibleWidth = 1f;
            footerElement.flexibleHeight = 0f;
        }
    }

    private static void ConfigureHeaderButton(Button button, Transform headerTransform, float width)
    {
        if (button == null)
            return;

        button.transform.SetParent(headerTransform, false);
        LayoutElement element = GetOrAddLayoutElement(button.gameObject);
        element.minWidth = width;
        element.preferredWidth = width;
        element.minHeight = 44f;
        element.preferredHeight = 44f;
        element.flexibleWidth = 0f;
        element.flexibleHeight = 0f;
    }

    private static LayoutElement GetOrAddLayoutElement(GameObject target)
    {
        LayoutElement element = target.GetComponent<LayoutElement>();
        return element != null ? element : target.AddComponent<LayoutElement>();
    }

    private static void SetFooterText(TMP_Text footerText, string message)
    {
        if (footerText == null)
            return;

        footerText.gameObject.SetActive(true);
        footerText.SetText(message ?? string.Empty);
    }
}
