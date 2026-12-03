using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TeacherClassroomDashboardController : MonoBehaviour
{
    private const string MainMenuSceneName = "MainMenu";
    private const int StudentsPerPage = 12;
    private static readonly Color UploadedStudentColor =
        new(0.953f, 0.420f, 0.404f, 1f);
    private static readonly Color PendingStudentColor =
        new(0.92f, 0.92f, 0.92f, 1f);
    private static readonly Color ActiveStudentColor =
        new(0.73f, 0.87f, 0.77f, 1f);
    private static readonly Color SelectedStudentTabColor =
        new(0.96f, 0.81f, 0.53f, 1f);
    private static readonly Color IdleStudentTabColor =
        new(0.985f, 0.985f, 0.985f, 1f);
    private static readonly string[] DashboardChapterIds =
    {
        "chapter_1",
        "chapter_2",
        "chapter_3"
    };

    [Header("Dashboard Hierarchy")]
    [SerializeField] private GameObject dashboardRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text classroomSummaryText;
    [SerializeField] private TMP_Text studentSummaryText;
    [SerializeField] private Button studentUploadsTab;
    [SerializeField] private Button activeStatusTab;
    [SerializeField] private Transform studentCardsRoot;
    [SerializeField] private TMP_Text studentPageText;
    [SerializeField] private Button previousStudentsButton;
    [SerializeField] private Button nextStudentsButton;
    [SerializeField] private TMP_Text analyticsOverviewText;
    [SerializeField] private TMP_Dropdown chapterDropdown;
    [SerializeField] private AnalyticsMetricBarView engagementMetric;
    [SerializeField] private AnalyticsMetricBarView quizMetric;
    [SerializeField] private AnalyticsMetricBarView dialogueMetric;
    [SerializeField] private AnalyticsMetricBarView artifactMetric;
    [SerializeField] private TextAsset artifactCatalogJson;
    [SerializeField] private Button artifactDetailsButton;
    [SerializeField] private ArtifactDiscoveryDetailsOverlay artifactDetailsOverlay;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button backButton;

    [Header("Classroom Settings")]
    [SerializeField] private Button settingsButton;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private TMP_InputField classroomNameInput;
    [SerializeField] private TMP_InputField classroomPasswordInput;
    [SerializeField] private TMP_Text settingsStatusText;
    [SerializeField] private Button saveSettingsButton;
    [SerializeField] private Button closeSettingsButton;

    private ClassroomDashboardResponse dashboardData;
    private IReadOnlyList<ClassroomMemberSummary> studentRoster;
    private int studentPage;
    private bool showActiveStatus;
    private bool isBusy;
    private ClassroomChapterAnalyticsAggregate selectedAnalyticsChapter;

    private void Awake()
    {
        refreshButton?.onClick.AddListener(RefreshDashboard);
        backButton?.onClick.AddListener(ReturnToMainMenu);
        settingsButton?.onClick.AddListener(OpenSettings);
        saveSettingsButton?.onClick.AddListener(SaveSettings);
        closeSettingsButton?.onClick.AddListener(CloseSettings);
        settingsPanel?.SetActive(false);
        previousStudentsButton?.onClick.AddListener(ShowPreviousStudents);
        nextStudentsButton?.onClick.AddListener(ShowNextStudents);
        studentUploadsTab?.onClick.AddListener(ShowStudentUploads);
        activeStatusTab?.onClick.AddListener(ShowActiveStatus);
        chapterDropdown?.onValueChanged.AddListener(RenderChapter);
        ConfigureArtifactDiscoveryDetails();
        dashboardRoot?.SetActive(true);
        SetInteractable(false);
    }

    private async void Start()
    {
        if (!PlayerSession.IsSignedIn)
            await AccountAuthenticationService.RestoreCachedSessionAsync();

        if (PlayerSession.EffectiveRole != AccountRole.Teacher ||
            !TeacherClassroomDashboardLaunchContext.HasRoom)
        {
            TeacherClassroomDashboardLaunchContext.Clear();
            SceneManager.LoadScene(MainMenuSceneName);
            return;
        }

        PopulateChapterDropdown();
        RenderDashboard();
        await LoadDashboardAsync();
    }

    private void OnDestroy()
    {
        refreshButton?.onClick.RemoveListener(RefreshDashboard);
        backButton?.onClick.RemoveListener(ReturnToMainMenu);
        settingsButton?.onClick.RemoveListener(OpenSettings);
        saveSettingsButton?.onClick.RemoveListener(SaveSettings);
        closeSettingsButton?.onClick.RemoveListener(CloseSettings);
        previousStudentsButton?.onClick.RemoveListener(ShowPreviousStudents);
        nextStudentsButton?.onClick.RemoveListener(ShowNextStudents);
        studentUploadsTab?.onClick.RemoveListener(ShowStudentUploads);
        activeStatusTab?.onClick.RemoveListener(ShowActiveStatus);
        chapterDropdown?.onValueChanged.RemoveListener(RenderChapter);
        artifactDetailsButton?.onClick.RemoveListener(OpenArtifactDiscoveryDetails);
    }

    private async void RefreshDashboard()
    {
        if (!isBusy)
            await LoadDashboardAsync();
    }

    private async Task LoadDashboardAsync()
    {
        isBusy = true;
        SetInteractable(false);
        RenderStudentSummary("Loading classroom dashboard...");

        string roomId = TeacherClassroomDashboardLaunchContext.RoomId;
        if (ClassroomService.IsNoInternetConnection())
        {
            studentRoster = null;
            isBusy = false;
            SetInteractable(true);
            RenderStudentCards();
            RenderStudentSummary(ClassroomService.NoInternetConnectionMessage);
            return;
        }

        Task<IReadOnlyList<ClassroomMemberSummary>> rosterTask = LoadRosterAsync(roomId);
        ClassroomDashboardResponse response = await ClassroomService.GetDashboardAsync(roomId);
        studentRoster = await rosterTask;

        isBusy = false;
        SetInteractable(true);
        if (response == null || !response.success)
        {
            RenderStudentCards();
            string error = response?.error;
            RenderStudentSummary(string.IsNullOrWhiteSpace(error) || error.Length > 110
                ? "The classroom dashboard could not be loaded. Try Refresh."
                : error);
            return;
        }

        response.members ??= new List<ClassroomDashboardMember>();
        response.chapters ??= new List<ClassroomChapterAnalyticsAggregate>();
        foreach (ClassroomChapterAnalyticsAggregate chapter in response.chapters)
            chapter.artifacts ??= new List<ArtifactDiscoveryAggregate>();
        dashboardData = response;
        RenderDashboard();
    }

    private static async Task<IReadOnlyList<ClassroomMemberSummary>> LoadRosterAsync(string roomId)
    {
        try
        {
            return await ClassroomService.GetClassroomMembersAsync(roomId);
        }
        catch (System.Exception exception)
        {
            string message = ClassroomService.FormatServiceError(
                exception,
                "The student roster could not be loaded.");
            Debug.LogWarning($"The student roster could not be loaded. {message}");
            return null;
        }
    }

    private void ReturnToMainMenu()
    {
        if (isBusy)
            return;

        TeacherClassroomDashboardLaunchContext.Clear();
        SceneManager.LoadScene(MainMenuSceneName);
    }

    private void OpenSettings()
    {
        if (isBusy || settingsPanel == null)
            return;

        classroomNameInput.text =
            dashboardData?.roomName ?? TeacherClassroomDashboardLaunchContext.RoomName;
        classroomPasswordInput.text =
            dashboardData?.joinCode ?? TeacherClassroomDashboardLaunchContext.JoinCode;
        SetText(settingsStatusText, string.Empty);
        SetInteractable(false);
        settingsPanel.SetActive(true);
        classroomNameInput.Select();
    }

    private void CloseSettings()
    {
        if (isBusy)
            return;

        settingsPanel.SetActive(false);
        SetInteractable(true);
        RenderStudentCards();
        settingsButton.Select();
    }

    private async void SaveSettings()
    {
        if (isBusy)
            return;

        isBusy = true;
        SetSettingsInteractable(false);
        SetText(settingsStatusText, "Saving classroom settings...");
        try
        {
            ClassroomOperationResult result = await ClassroomService.UpdateSettingsAsync(
                TeacherClassroomDashboardLaunchContext.RoomId,
                classroomNameInput.text,
                classroomPasswordInput.text);
            if (!result.Success)
            {
                SetText(settingsStatusText, result.Error);
                return;
            }

            ClassroomSummary classroom = result.Classroom;
            TeacherClassroomDashboardLaunchContext.Set(classroom);
            if (dashboardData != null)
            {
                dashboardData.roomName = classroom.roomName;
                dashboardData.joinCode = classroom.joinCode;
                dashboardData.status = classroom.status;
            }
            classroomNameInput.text = classroom.roomName;
            classroomPasswordInput.text = classroom.joinCode;
            SetText(settingsStatusText, "Classroom settings saved.");
            RenderDashboard();
        }
        finally
        {
            isBusy = false;
            SetSettingsInteractable(true);
        }
    }

    private void SetSettingsInteractable(bool interactable)
    {
        classroomNameInput.interactable = interactable;
        classroomPasswordInput.interactable = interactable;
        saveSettingsButton.interactable = interactable;
        closeSettingsButton.interactable = interactable;
    }

    private void RenderDashboard()
    {
        string roomName = dashboardData?.roomName;
        if (string.IsNullOrWhiteSpace(roomName))
            roomName = TeacherClassroomDashboardLaunchContext.RoomName;
        if (string.IsNullOrWhiteSpace(roomName))
            roomName = "Classroom";
        SetText(titleText, $"{roomName} Dashboard");

        string joinCode = dashboardData?.joinCode;
        if (string.IsNullOrWhiteSpace(joinCode))
            joinCode = TeacherClassroomDashboardLaunchContext.JoinCode;
        string roomStatus = dashboardData?.status;
        if (string.IsNullOrWhiteSpace(roomStatus))
            roomStatus = TeacherClassroomDashboardLaunchContext.RoomStatus;
        SetText(classroomSummaryText,
            $"Join code: {(string.IsNullOrWhiteSpace(joinCode) ? "-" : joinCode)}\n" +
            $"Status: {(string.IsNullOrWhiteSpace(roomStatus) ? "-" : roomStatus)}");
        RenderStudentSummary();

        RenderChapter(chapterDropdown != null ? chapterDropdown.value : 0);
    }

    private void RenderStudentSummary(string message = null)
    {
        string totalStudents = dashboardData?.members?.Count.ToString() ?? "-";
        string uploadedStudents = dashboardData?.participantCount.ToString() ?? "-";
        string summary = $"Students: {totalStudents}\nAnalytics uploaded: {uploadedStudents}";
        if (!string.IsNullOrWhiteSpace(message))
            summary += "\n" + message;
        SetText(studentSummaryText, summary);
    }

    private void RenderStudentCards()
    {
        if (studentCardsRoot == null)
            return;

        int memberCount = GetVisibleStudentCount();
        int pageCount = Mathf.Max(1, Mathf.CeilToInt(memberCount / (float)StudentsPerPage));
        studentPage = Mathf.Clamp(studentPage, 0, pageCount - 1);
        int firstMemberIndex = studentPage * StudentsPerPage;
        for (int index = 0; index < studentCardsRoot.childCount; index++)
        {
            GameObject card = studentCardsRoot.GetChild(index).gameObject;
            int memberIndex = firstMemberIndex + index;
            bool visible = index < StudentsPerPage && memberIndex < memberCount;
            card.SetActive(visible);
            if (!visible)
                continue;

            string studentName;
            string status;
            Color cardColor;
            if (showActiveStatus)
            {
                ClassroomMemberSummary member = studentRoster[memberIndex];
                studentName = member.inGameName;
                status = string.IsNullOrWhiteSpace(member.status) ? "Unknown" : member.status;
                cardColor = string.Equals(status, "Active", System.StringComparison.OrdinalIgnoreCase)
                    ? ActiveStudentColor
                    : PendingStudentColor;
            }
            else
            {
                ClassroomDashboardMember member = dashboardData.members[memberIndex];
                bool uploadedSelectedChapter = HasUploadedSelectedChapter(member);
                studentName = member.inGameName;
                status = uploadedSelectedChapter ? "Analytics uploaded" : "Not uploaded";
                cardColor = uploadedSelectedChapter ? UploadedStudentColor : PendingStudentColor;
            }

            TMP_Text label = card.GetComponentInChildren<TMP_Text>(true);
            label?.SetText($"{studentName}\n{status}");

            Image background = card.GetComponent<Image>();
            if (background != null)
                background.color = cardColor;

            Button button = card.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.enabled = false;
            }
        }

        string pageLabel = $"Page {studentPage + 1} of {pageCount}";
        if (showActiveStatus && memberCount == 0)
            pageLabel = studentRoster == null ? "Roster unavailable" : "No students";
        SetText(studentPageText, pageLabel);
        if (previousStudentsButton != null)
            previousStudentsButton.interactable = !isBusy && studentPage > 0;
        if (nextStudentsButton != null)
            nextStudentsButton.interactable = !isBusy && studentPage + 1 < pageCount;
    }

    private int GetVisibleStudentCount()
    {
        return showActiveStatus
            ? studentRoster?.Count ?? 0
            : dashboardData?.members?.Count ?? 0;
    }

    private void ShowStudentUploads() => SetStudentView(false);

    private void ShowActiveStatus() => SetStudentView(true);

    private void SetStudentView(bool activeStatus)
    {
        if (isBusy || showActiveStatus == activeStatus)
            return;

        showActiveStatus = activeStatus;
        studentPage = 0;
        if (studentUploadsTab != null && studentUploadsTab.targetGraphic != null)
            studentUploadsTab.targetGraphic.color = activeStatus ? IdleStudentTabColor : SelectedStudentTabColor;
        if (activeStatusTab != null && activeStatusTab.targetGraphic != null)
            activeStatusTab.targetGraphic.color = activeStatus ? SelectedStudentTabColor : IdleStudentTabColor;
        RenderStudentCards();
    }

    private void ShowPreviousStudents()
    {
        if (isBusy || studentPage <= 0)
            return;

        studentPage--;
        RenderStudentCards();
    }

    private void ShowNextStudents()
    {
        int memberCount = GetVisibleStudentCount();
        int pageCount = Mathf.Max(1, Mathf.CeilToInt(
            memberCount / (float)StudentsPerPage));
        if (isBusy || studentPage + 1 >= pageCount)
            return;

        studentPage++;
        RenderStudentCards();
    }

    private void PopulateChapterDropdown()
    {
        if (chapterDropdown == null)
            return;

        List<string> options = new(DashboardChapterIds.Length);
        foreach (string chapterId in DashboardChapterIds)
            options.Add(FormatChapterLabel(chapterId));
        chapterDropdown.ClearOptions();
        chapterDropdown.AddOptions(options);
        chapterDropdown.SetValueWithoutNotify(0);
        chapterDropdown.RefreshShownValue();
    }

    private void RenderChapter(int chapterIndex)
    {
        RenderStudentCards();
        if (dashboardData == null)
        {
            selectedAnalyticsChapter = null;
            SetText(analyticsOverviewText,
                "Load the dashboard to view classroom analytics.");
            SetMetricsVisible(false);
            return;
        }

        int safeChapterIndex = Mathf.Clamp(chapterIndex, 0, DashboardChapterIds.Length - 1);
        string chapterId = DashboardChapterIds[safeChapterIndex];
        ClassroomChapterAnalyticsAggregate chapter = dashboardData.chapters.Find(candidate =>
            string.Equals(candidate.chapterId, chapterId,
                System.StringComparison.OrdinalIgnoreCase));
        selectedAnalyticsChapter = chapter;
        string playtime = chapter == null
            ? "Unavailable"
            : FormatPlaytime(chapter.averagePlayTimeSeconds);
        string overview =
            $"Unique uploads: {dashboardData.participantCount} of {dashboardData.members.Count} students\n" +
            $"{FormatChapterLabel(chapterId).ToUpperInvariant()} AVERAGE RESULTS\n" +
            $"Chapter participants: {chapter?.participantCount ?? 0}\n" +
            $"Average playtime: {playtime}";
        if (chapter == null)
        {
            SetText(analyticsOverviewText,
                overview + "\nNo completed chapter analytics have been uploaded yet.");
            SetMetricsVisible(false);
            return;
        }

        SetText(analyticsOverviewText, overview);

        SetMetricsVisible(true);
        engagementMetric.SetValue("Engagement", chapter.averageEngagementRatePercent);
        quizMetric.SetValue("Quiz Score", chapter.averageQuizScoreRatePercent);
        dialogueMetric.SetValue(
            "Dialogue Attention",
            100d - chapter.averageDialogueSkipRatePercent,
            $"Skip rate: {chapter.averageDialogueSkipRatePercent:0.0}%");
        artifactMetric.SetValue(
            "Artifact Discovery",
            chapter.averageArtifactDiscoveryRatePercent,
            chapter.artifactDetailParticipantCount > 0
                ? $"Select for individual rates\n{chapter.artifactDetailParticipantCount} detailed uploads"
                : "Select for individual rates\nNo detailed uploads yet");
    }

    private void ConfigureArtifactDiscoveryDetails()
    {
        if (artifactDetailsButton == null || artifactDetailsOverlay == null)
            return;

        artifactDetailsButton.onClick.AddListener(OpenArtifactDiscoveryDetails);
        artifactDetailsOverlay.Hide();
    }

    private void OpenArtifactDiscoveryDetails()
    {
        if (selectedAnalyticsChapter == null || artifactDetailsOverlay == null)
            return;

        artifactDetailsOverlay.Show(
            FormatChapterLabel(selectedAnalyticsChapter.chapterId),
            artifactCatalogJson,
            selectedAnalyticsChapter.artifacts,
            selectedAnalyticsChapter.artifactDetailParticipantCount);
    }

    private bool HasUploadedSelectedChapter(ClassroomDashboardMember member)
    {
        if (member?.uploadedChapterIds == null || chapterDropdown == null)
            return member?.hasUploadedAnalytics == true;

        int chapterIndex = Mathf.Clamp(
            chapterDropdown.value, 0, DashboardChapterIds.Length - 1);
        string chapterId = DashboardChapterIds[chapterIndex];
        return member.uploadedChapterIds.Exists(uploadedChapterId =>
            string.Equals(uploadedChapterId, chapterId,
                System.StringComparison.OrdinalIgnoreCase));
    }

    private void SetMetricsVisible(bool visible)
    {
        engagementMetric?.SetVisible(visible);
        quizMetric?.SetVisible(visible);
        dialogueMetric?.SetVisible(visible);
        artifactMetric?.SetVisible(visible);
    }

    private void SetInteractable(bool interactable)
    {
        if (refreshButton != null)
            refreshButton.interactable = interactable;
        if (backButton != null)
            backButton.interactable = interactable;
        if (settingsButton != null)
            settingsButton.interactable = interactable;
        if (chapterDropdown != null)
            chapterDropdown.interactable = interactable;
        if (studentUploadsTab != null)
            studentUploadsTab.interactable = interactable;
        if (activeStatusTab != null)
            activeStatusTab.interactable = interactable;
        if (previousStudentsButton != null)
            previousStudentsButton.interactable = interactable;
        if (nextStudentsButton != null)
            nextStudentsButton.interactable = interactable;
        if (artifactDetailsButton != null)
            artifactDetailsButton.interactable = interactable;
    }

    private static void SetText(TMP_Text target, string value)
    {
        target?.SetText(value ?? string.Empty);
    }

    private static string FormatChapterLabel(string chapterId)
    {
        return string.IsNullOrWhiteSpace(chapterId)
            ? "Unknown Chapter"
            : System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
                chapterId.Replace('_', ' '));
    }

    private static string FormatPlaytime(double seconds)
    {
        int totalSeconds = Mathf.Max(0, (int)System.Math.Round(seconds));
        return $"{totalSeconds / 60}m {totalSeconds % 60:00}s";
    }
}
