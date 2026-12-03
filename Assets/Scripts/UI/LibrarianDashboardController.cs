using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LibrarianDashboardController : MonoBehaviour
{
    private const string MainMenuSceneName = "MainMenu";
    private static readonly string[] DashboardChapterIds =
    {
        "chapter_1",
        "chapter_2",
        "chapter_3"
    };

    [Header("Navigation")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button teacherVerificationTabButton;
    [SerializeField] private Button globalAnalyticsTabButton;
    [SerializeField] private GameObject teacherVerificationRoot;
    [SerializeField] private GameObject globalAnalyticsRoot;
    [SerializeField] private TMP_Text statusText;

    [Header("Global Analytics")]
    [SerializeField] private TMP_Dropdown chapterDropdown;
    [SerializeField] private Button[] chapterTabButtons;
    [SerializeField] private Image[] chapterTabBackgrounds;
    [SerializeField] private TMP_Text[] chapterTabTexts;
    [SerializeField] private TMP_Text globalParticipantsText;
    [SerializeField] private TMP_Text globalAveragePlaytimeText;
    [SerializeField] private TMP_Text globalResultsHeaderText;
    [SerializeField] private TMP_Text globalAnalyticsText;
    [SerializeField] private Button refreshGlobalAnalyticsButton;
    [SerializeField] private TMP_Text lastUpdatedText;
    [SerializeField] private TMP_Text engagementCardText;
    [SerializeField] private TMP_Text quizScoreCardText;
    [SerializeField] private TMP_Text dialogueSkipCardText;
    [SerializeField] private TMP_Text artifactDiscoveryAverageText;
    [SerializeField] private GameObject artifactDiscoveryTable;
    [SerializeField] private TextAsset artifactCatalogJson;
    [SerializeField] private ScrollRect artifactDiscoveryScroll;
    [SerializeField] private RectTransform artifactDiscoveryContent;
    [SerializeField] private GameObject artifactDiscoveryRowPrefab;
    [SerializeField] private AnalyticsMetricBarView engagementMetric;
    [SerializeField] private AnalyticsMetricBarView quizScoreMetric;
    [SerializeField] private AnalyticsMetricBarView dialogueAttentionMetric;
    [SerializeField] private AnalyticsMetricBarView artifactDiscoveryMetric;

    [Header("Teacher Verification")]
    [SerializeField] private TMP_Text teacherRequestText;
    [SerializeField] private Button previousTeacherButton;
    [SerializeField] private Button nextTeacherButton;
    [SerializeField] private Button refreshTeachersButton;
    [SerializeField] private Button approveTeacherButton;
    [SerializeField] private Button rejectTeacherButton;
    [SerializeField] private TMP_Text pendingRequestCountText;
    [SerializeField] private TMP_Text approvedAccountCountText;
    [SerializeField] private TMP_Text declinedRequestCountText;
    [SerializeField] private Button pendingRequestsTabButton;
    [SerializeField] private Button allRequestsTabButton;
    [SerializeField] private Image pendingRequestsTabBackground;
    [SerializeField] private Image allRequestsTabBackground;
    [SerializeField] private TMP_Text pendingRequestsTabText;
    [SerializeField] private TMP_Text allRequestsTabText;
    [SerializeField] private Transform teacherTableContent;
    [SerializeField] private TeacherRequestRowView teacherRequestRowTemplate;
    [SerializeField] private TMP_Text teacherTableEmptyText;

    private readonly List<TeacherReviewRequest> teacherRequests = new();
    private bool hasLoadedTeacherRequests;
    private readonly List<GlobalChapterAnalyticsAggregate> analyticsChapters = new();
    private int selectedTeacherIndex;
    private int pendingDecision;
    private bool isBusy;
    private UnityAction[] chapterTabActions;
    private bool showAllTeacherRequests;
    private string pendingReviewAccountId = string.Empty;
    private int pendingReviewDecision;
    private string dashboardStatusMessage = string.Empty;
    private readonly List<TeacherRequestRowView> activeTeacherRows = new();
    private readonly List<ArtifactDiscoveryRowView> artifactDiscoveryRows = new();

    private static readonly Color SelectedChapterColor =
        new(0.953f, 0.420f, 0.404f, 1f);
    private static readonly Color UnselectedChapterColor =
        new(0.985f, 0.985f, 0.985f, 1f);
    private static readonly Color SelectedChapterTextColor =
        new(0.045f, 0.045f, 0.045f, 1f);
    private static readonly Color UnselectedChapterTextColor =
        new(0.045f, 0.045f, 0.045f, 1f);

    private void Awake()
    {
        backButton.onClick.AddListener(ReturnToMainMenu);
        teacherVerificationTabButton.onClick.AddListener(ShowTeacherVerification);
        globalAnalyticsTabButton.onClick.AddListener(ShowGlobalAnalytics);
        refreshGlobalAnalyticsButton?.onClick.AddListener(RefreshGlobalAnalytics);
        previousTeacherButton?.onClick.AddListener(ShowPreviousTeacher);
        nextTeacherButton?.onClick.AddListener(ShowNextTeacher);
        refreshTeachersButton?.onClick.AddListener(RefreshPendingTeachers);
        approveTeacherButton?.onClick.AddListener(ApproveSelectedTeacher);
        rejectTeacherButton?.onClick.AddListener(RejectSelectedTeacher);
        pendingRequestsTabButton?.onClick.AddListener(ShowPendingTeacherRequests);
        allRequestsTabButton?.onClick.AddListener(ShowAllTeacherRequests);
        if (chapterDropdown != null)
            chapterDropdown.onValueChanged.AddListener(ShowSelectedAnalyticsChapter);
        BindChapterTabs();
        teacherVerificationRoot.SetActive(false);
        globalAnalyticsRoot.SetActive(false);
        SetBusy(true);
    }

    private async void Start()
    {
        if (!PlayerSession.IsSignedIn)
            await AccountAuthenticationService.RestoreCachedSessionAsync();

        if (PlayerSession.EffectiveRole != AccountRole.Librarian)
        {
            SceneManager.LoadScene(MainMenuSceneName);
            return;
        }

        SetBusy(false);
        await ShowTeacherVerificationAsync();
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(ReturnToMainMenu);
        teacherVerificationTabButton.onClick.RemoveListener(ShowTeacherVerification);
        globalAnalyticsTabButton.onClick.RemoveListener(ShowGlobalAnalytics);
        refreshGlobalAnalyticsButton?.onClick.RemoveListener(RefreshGlobalAnalytics);
        previousTeacherButton?.onClick.RemoveListener(ShowPreviousTeacher);
        nextTeacherButton?.onClick.RemoveListener(ShowNextTeacher);
        refreshTeachersButton?.onClick.RemoveListener(RefreshPendingTeachers);
        approveTeacherButton?.onClick.RemoveListener(ApproveSelectedTeacher);
        rejectTeacherButton?.onClick.RemoveListener(RejectSelectedTeacher);
        pendingRequestsTabButton?.onClick.RemoveListener(ShowPendingTeacherRequests);
        allRequestsTabButton?.onClick.RemoveListener(ShowAllTeacherRequests);
        if (chapterDropdown != null)
            chapterDropdown.onValueChanged.RemoveListener(ShowSelectedAnalyticsChapter);
        UnbindChapterTabs();
    }

    private void ReturnToMainMenu()
    {
        if (!isBusy)
            SceneManager.LoadScene(MainMenuSceneName);
    }

    private void ShowTeacherVerification()
    {
        _ = ShowTeacherVerificationAsync();
    }

    private async Task ShowTeacherVerificationAsync()
    {
        teacherVerificationRoot.SetActive(true);
        globalAnalyticsRoot.SetActive(false);
        UpdateSectionTabState(showingGlobalAnalytics: false);
        await LoadPendingTeachers();
    }

    private void ShowGlobalAnalytics()
    {
        _ = ShowGlobalAnalyticsAsync();
    }

    private async Task ShowGlobalAnalyticsAsync()
    {
        teacherVerificationRoot.SetActive(false);
        globalAnalyticsRoot.SetActive(true);
        UpdateSectionTabState(showingGlobalAnalytics: true);
        await LoadGlobalAnalyticsAsync();
    }

    private void RefreshGlobalAnalytics()
    {
        _ = LoadGlobalAnalyticsAsync();
    }

    private async Task LoadGlobalAnalyticsAsync()
    {
        SetBusy(true);
        SetStatusText("Loading Global Analytics...");
        globalAnalyticsText.SetText("Loading aggregated results...");
        if (chapterDropdown != null)
            chapterDropdown.gameObject.SetActive(false);

        GlobalAnalyticsDashboardResult result =
            await GlobalAnalyticsDashboardService.LoadAsync();

        SetBusy(false);

        if (!result.Success)
        {
            globalAnalyticsText.SetText("Global Analytics could not be loaded.");
            SetText(lastUpdatedText, "LAST UPDATED: -");
            SetStatusText(result.Error);
            return;
        }

        SetStatusText(string.Empty);
        RenderGlobalAnalytics(result.Response);
        SetText(lastUpdatedText, $"LAST UPDATED: {DateTime.Now:hh:mm:ss tt}");
    }

    private void UpdateSectionTabState(bool showingGlobalAnalytics)
    {
        SetSectionTabVisual(
            teacherVerificationTabButton,
            selected: !showingGlobalAnalytics);
        SetSectionTabVisual(
            globalAnalyticsTabButton,
            selected: showingGlobalAnalytics);
    }

    private static void SetSectionTabVisual(Button button, bool selected)
    {
        if (button == null)
            return;

        if (button.TryGetComponent(out Image background))
            background.color = selected ? SelectedChapterColor : UnselectedChapterColor;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = UnselectedChapterTextColor;
    }

    private void RenderGlobalAnalytics(GlobalAnalyticsDashboardResponse response)
    {
        analyticsChapters.Clear();
        if (response?.chapters != null)
        {
            foreach (GlobalChapterAnalyticsAggregate chapter in response.chapters)
            {
                if (chapter != null)
                    analyticsChapters.Add(chapter);
            }
        }

        PopulateChapterDropdown();
        ShowSelectedAnalyticsChapter(0);
    }

    private void PopulateChapterDropdown()
    {
        bool hasChapterTabs = chapterTabButtons != null &&
                              chapterTabButtons.Length >= DashboardChapterIds.Length;

        if (hasChapterTabs)
        {
            if (chapterDropdown != null)
                chapterDropdown.gameObject.SetActive(false);

            UpdateChapterTabState(0);
            return;
        }

        if (chapterDropdown == null)
            return;

        List<string> options = new(DashboardChapterIds.Length);
        foreach (string chapterId in DashboardChapterIds)
            options.Add(FormatChapterLabel(chapterId));

        chapterDropdown.ClearOptions();
        chapterDropdown.AddOptions(options);
        chapterDropdown.SetValueWithoutNotify(0);
        chapterDropdown.RefreshShownValue();
        chapterDropdown.gameObject.SetActive(true);
    }

    private void ShowSelectedAnalyticsChapter(int chapterIndex)
    {
        int safeIndex = Mathf.Clamp(chapterIndex, 0, DashboardChapterIds.Length - 1);
        UpdateChapterTabState(safeIndex);
        string selectedChapterId = DashboardChapterIds[safeIndex];
        GlobalChapterAnalyticsAggregate chapter = analyticsChapters.Find(candidate =>
            string.Equals(candidate.chapterId, selectedChapterId,
                System.StringComparison.OrdinalIgnoreCase));

        if (chapter == null)
        {
            SetText(globalParticipantsText,
                "<size=34><b>0</b></size>\n" +
                "<size=15>UNIQUE PARTICIPANTS</size>");
            SetText(globalAveragePlaytimeText,
                "<size=34><b>-</b></size>\n<size=15>AVERAGE PLAYTIME</size>");
            SetText(globalResultsHeaderText,
                $"<b>{FormatChapterLabel(selectedChapterId)} AVERAGE RESULTS</b>");
            globalAnalyticsText.SetText(
                "No official submissions have been received for this chapter yet.");
            SetMetricsVisible(false);
            return;
        }

        SetText(globalParticipantsText,
            $"<size=34><b>{chapter.participantCount}</b></size>\n" +
            "<size=15>UNIQUE PARTICIPANTS</size>");
        SetText(globalAveragePlaytimeText,
            $"<size=34><b>{FormatPlaytime(chapter.averagePlayTimeSeconds)}</b></size>\n" +
            "<size=15>AVERAGE PLAYTIME</size>");
        SetText(globalResultsHeaderText,
            $"<b>{FormatChapterLabel(chapter.chapterId)} AVERAGE RESULTS</b>");

        globalAnalyticsText.SetText(string.Empty);
        SetMetricsVisible(true);
        SetText(engagementCardText,
            $"<size=34><b>{chapter.averageEngagementRatePercent:0.#}%</b></size>\n" +
            "<size=14>PLAYER ENGAGEMENT</size>");
        SetText(quizScoreCardText,
            $"<size=34><b>{chapter.averageQuizScoreRatePercent:0.#}%</b></size>\n" +
            "<size=14>AVERAGE QUIZ SCORE</size>");
        SetText(dialogueSkipCardText,
            $"<size=34><b>{chapter.averageDialogueSkipRatePercent:0.#}%</b></size>\n" +
            "<size=14>DIALOGUE SKIP RATE</size>");
        SetText(artifactDiscoveryAverageText,
            $"AVG  {chapter.averageArtifactDiscoveryRatePercent:0.#}%  /  SCROLL");
        RenderArtifactDiscoveryList(chapter);

        if (engagementCardText == null)
            engagementMetric?.SetValue("Engagement", chapter.averageEngagementRatePercent);
        if (quizScoreCardText == null)
            quizScoreMetric?.SetValue("Quiz Score", chapter.averageQuizScoreRatePercent);
        if (dialogueSkipCardText == null)
        {
            dialogueAttentionMetric?.SetValue(
                "Dialogue Attention",
                100d - chapter.averageDialogueSkipRatePercent,
                $"Skip rate: {chapter.averageDialogueSkipRatePercent:0.0}%");
        }
        if (artifactDiscoveryTable == null)
        {
            artifactDiscoveryMetric?.SetValue(
                "Artifact Discovery",
                chapter.averageArtifactDiscoveryRatePercent);
        }
    }

    private void RenderArtifactDiscoveryList(GlobalChapterAnalyticsAggregate chapter)
    {
        foreach (ArtifactDiscoveryRowView row in artifactDiscoveryRows)
        {
            if (row != null)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
        }
        artifactDiscoveryRows.Clear();

        if (artifactDiscoveryContent == null || artifactDiscoveryRowPrefab == null)
            return;

        List<ArtifactCatalogDisplayEntry> catalog = ArtifactJson.GetDisplayEntries(
            artifactCatalogJson,
            GameLanguage.CurrentCode);
        Dictionary<string, ArtifactDiscoveryAggregate> aggregateById = new(
            StringComparer.OrdinalIgnoreCase);
        if (chapter?.artifacts != null)
        {
            foreach (ArtifactDiscoveryAggregate aggregate in chapter.artifacts)
            {
                if (aggregate != null && !string.IsNullOrWhiteSpace(aggregate.artifactId))
                    aggregateById[aggregate.artifactId.Trim()] = aggregate;
            }
        }

        for (int index = 0; index < catalog.Count; index++)
        {
            ArtifactCatalogDisplayEntry entry = catalog[index];
            aggregateById.TryGetValue(entry.ArtifactId, out ArtifactDiscoveryAggregate aggregate);
            int discoveries = aggregate?.discoveryCount ?? 0;
            string rate = chapter.artifactDetailParticipantCount > 0
                ? $"{discoveries * 100d / chapter.artifactDetailParticipantCount:0.#}%"
                : "-";
            GameObject rowObject = Instantiate(
                artifactDiscoveryRowPrefab,
                artifactDiscoveryContent,
                false);
            ArtifactDiscoveryRowView row = rowObject.GetComponent<ArtifactDiscoveryRowView>();
            if (row == null)
            {
                Destroy(rowObject);
                continue;
            }
            row.name = $"Artifact Discovery Row {index + 1}";
            if (artifactDiscoveryAverageText != null)
            {
                foreach (TMP_Text label in row.GetComponentsInChildren<TMP_Text>(true))
                    label.font = artifactDiscoveryAverageText.font;
            }

            row.Bind(entry.DisplayName, rate);
            artifactDiscoveryRows.Add(row);
        }

        if (artifactDiscoveryScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(artifactDiscoveryContent);
            artifactDiscoveryScroll.verticalNormalizedPosition = 1f;
        }
    }

    private void SetMetricsVisible(bool visible)
    {
        if (engagementCardText != null)
            engagementCardText.gameObject.SetActive(visible);
        if (quizScoreCardText != null)
            quizScoreCardText.gameObject.SetActive(visible);
        if (dialogueSkipCardText != null)
            dialogueSkipCardText.gameObject.SetActive(visible);
        if (artifactDiscoveryTable != null)
            artifactDiscoveryTable.SetActive(visible);

        // Retain compatibility with the previous bar-based scene layout.
        if (engagementCardText == null)
            engagementMetric?.SetVisible(visible);
        if (quizScoreCardText == null)
            quizScoreMetric?.SetVisible(visible);
        if (dialogueSkipCardText == null)
            dialogueAttentionMetric?.SetVisible(visible);
        if (artifactDiscoveryTable == null)
            artifactDiscoveryMetric?.SetVisible(visible);
    }

    private void BindChapterTabs()
    {
        if (chapterTabButtons == null)
            return;

        int count = Mathf.Min(chapterTabButtons.Length, DashboardChapterIds.Length);
        chapterTabActions = new UnityAction[count];
        for (int index = 0; index < count; index++)
        {
            int tabIndex = index;
            chapterTabActions[index] = () => ShowSelectedAnalyticsChapter(tabIndex);
            chapterTabButtons[index]?.onClick.AddListener(chapterTabActions[index]);
        }
    }

    private void UnbindChapterTabs()
    {
        if (chapterTabButtons == null || chapterTabActions == null)
            return;

        int count = Mathf.Min(chapterTabButtons.Length, chapterTabActions.Length);
        for (int index = 0; index < count; index++)
            chapterTabButtons[index]?.onClick.RemoveListener(chapterTabActions[index]);
    }

    private void UpdateChapterTabState(int selectedIndex)
    {
        if (chapterTabButtons == null)
            return;

        for (int index = 0; index < chapterTabButtons.Length; index++)
        {
            bool selected = index == selectedIndex;
            if (chapterTabBackgrounds != null && index < chapterTabBackgrounds.Length &&
                chapterTabBackgrounds[index] != null)
            {
                chapterTabBackgrounds[index].color = selected
                    ? SelectedChapterColor
                    : UnselectedChapterColor;
            }

            if (chapterTabTexts != null && index < chapterTabTexts.Length &&
                chapterTabTexts[index] != null)
            {
                chapterTabTexts[index].color = selected
                    ? SelectedChapterTextColor
                    : UnselectedChapterTextColor;
            }
        }
    }

    private static void SetText(TMP_Text target, string value)
    {
        if (target != null)
            target.SetText(value);
    }

    private void SetStatusText(string value)
    {
        dashboardStatusMessage = value ?? string.Empty;
        SetText(statusText, dashboardStatusMessage);

        if (teacherVerificationRoot == null || !teacherVerificationRoot.activeSelf ||
            teacherTableEmptyText == null)
            return;

        if (string.IsNullOrWhiteSpace(dashboardStatusMessage))
        {
            teacherTableEmptyText.gameObject.SetActive(false);
            return;
        }

        teacherTableEmptyText.SetText(dashboardStatusMessage);
        teacherTableEmptyText.gameObject.SetActive(true);
    }

    private static string FormatPlaytime(double seconds)
    {
        int totalSeconds = Mathf.Max(0, (int)System.Math.Round(seconds));
        int minutes = totalSeconds / 60;
        int remainingSeconds = totalSeconds % 60;
        return $"{minutes}m {remainingSeconds:00}s";
    }

    private static string FormatMetricBar(string label, double percentage)
    {
        const int SegmentCount = 20;
        double safePercentage = System.Math.Clamp(percentage, 0d, 100d);
        int filledSegments = (int)System.Math.Round(
            safePercentage * SegmentCount / 100d,
            System.MidpointRounding.AwayFromZero);
        string filled = new('█', filledSegments);
        string empty = new('░', SegmentCount - filledSegments);
        return $"{label}  •  {safePercentage:0.0}%\n" +
               $"<color=#D6A84B>{filled}</color><color=#5B554D>{empty}</color>";
    }

    private static string FormatChapterLabel(string chapterId)
    {
        return string.IsNullOrWhiteSpace(chapterId)
            ? "UNKNOWN CHAPTER"
            : chapterId.Replace('_', ' ').ToUpperInvariant();
    }

    private async void RefreshPendingTeachers()
    {
        await LoadPendingTeachers();
    }

    private void ShowPendingTeacherRequests()
    {
        showAllTeacherRequests = false;
        ResetDecision();
        RenderTeacherRequest();
    }

    private void ShowAllTeacherRequests()
    {
        showAllTeacherRequests = true;
        ResetDecision();
        RenderTeacherRequest();
    }

    private async Task LoadPendingTeachers()
    {
        SetBusy(true);
        SetStatusText("Loading Teacher requests...");
        TeacherRequestListResult result =
            await LibrarianVerificationService.GetPendingTeachersAsync();

        if (!result.Success)
        {
            SetStatusText(result.Error);
            SetBusy(false);
            return;
        }

        teacherRequests.Clear();
        teacherRequests.AddRange(result.Requests);
        hasLoadedTeacherRequests = true;
        selectedTeacherIndex = 0;
        ResetDecision();
        SetBusy(false);
    }

    private void ShowPreviousTeacher()
    {
        if (selectedTeacherIndex > 0)
            selectedTeacherIndex--;

        ResetDecision();
        RenderTeacherRequest();
    }

    private void ShowNextTeacher()
    {
        if (selectedTeacherIndex + 1 < teacherRequests.Count)
            selectedTeacherIndex++;

        ResetDecision();
        RenderTeacherRequest();
    }

    private void ApproveSelectedTeacher()
    {
        ReviewSelectedTeacher(approve: true);
    }

    private void RejectSelectedTeacher()
    {
        ReviewSelectedTeacher(approve: false);
    }

    private async void ReviewSelectedTeacher(bool approve)
    {
        if (teacherRequests.Count == 0 || isBusy)
            return;

        TeacherReviewRequest request = teacherRequests[selectedTeacherIndex];
        if (!IsTeacherStatus(request, "Pending"))
            return;

        int decision = approve ? 1 : -1;
        if (pendingDecision != decision)
        {
            pendingDecision = decision;
            SetStatusText(approve
                ? "Press Approve again to confirm. Teacher access remains locked until email confirmation."
                : "Press Reject again to confirm this Teacher request rejection.");
            return;
        }

        SetBusy(true);
        SetStatusText("Saving review...");
        AccountOperationResult result = await LibrarianVerificationService.ReviewAsync(
            request.accountId,
            approve);

        if (!result.Success)
        {
            SetBusy(false);
            ResetDecision();
            SetStatusText(result.Error);
            return;
        }

        ApplyCompletedTeacherReview(request, approve);
    }

    private async void ReviewTeacherRequest(TeacherReviewRequest request, bool approve)
    {
        if (isBusy || !IsTeacherStatus(request, "Pending"))
            return;

        int decision = approve ? 1 : -1;
        if (!string.Equals(pendingReviewAccountId, request.accountId,
                StringComparison.Ordinal) || pendingReviewDecision != decision)
        {
            pendingReviewAccountId = request.accountId;
            pendingReviewDecision = decision;
            SetStatusText(approve
                ? $"Press Approve again to confirm {request.fullName}. Teacher access remains locked until email confirmation."
                : $"Press Decline again to confirm the rejection of {request.fullName}.");
            return;
        }

        SetBusy(true);
        SetStatusText("Saving review...");
        AccountOperationResult result = await LibrarianVerificationService.ReviewAsync(
            request.accountId,
            approve);

        if (!result.Success)
        {
            SetBusy(false);
            ResetDecision();
            SetStatusText(result.Error);
            return;
        }

        ApplyCompletedTeacherReview(request, approve);
    }

    private void ApplyCompletedTeacherReview(TeacherReviewRequest request, bool approve)
    {
        request.teacherVerificationStatus = approve ? "AwaitingEmailConfirmation" : "Rejected";
        ResetDecision();
        SetStatusText(approve
            ? "Teacher approved and awaiting email confirmation."
            : "Teacher request declined.");
        SetBusy(false);
    }

    private void ResetDecision()
    {
        pendingDecision = 0;
        pendingReviewAccountId = string.Empty;
        pendingReviewDecision = 0;
        SetStatusText(string.Empty);
    }

    private void RenderTeacherRequest()
    {
        if (teacherTableContent != null && teacherRequestRowTemplate != null)
        {
            RenderTeacherRequestTable();
            return;
        }

        bool hasRequests = teacherRequests.Count > 0;
        bool canReview = !isBusy && hasRequests &&
                         IsTeacherStatus(teacherRequests[selectedTeacherIndex], "Pending");
        if (previousTeacherButton != null)
            previousTeacherButton.interactable = !isBusy && hasRequests && selectedTeacherIndex > 0;
        if (nextTeacherButton != null)
        {
            nextTeacherButton.interactable = !isBusy && hasRequests &&
                                             selectedTeacherIndex + 1 < teacherRequests.Count;
        }
        if (approveTeacherButton != null)
            approveTeacherButton.interactable = canReview;
        if (rejectTeacherButton != null)
            rejectTeacherButton.interactable = canReview;

        if (!hasRequests)
        {
            teacherRequestText.SetText("No pending Teacher requests.");
            return;
        }

        TeacherReviewRequest request = teacherRequests[selectedTeacherIndex];
        teacherRequestText.SetText(
            $"Request {selectedTeacherIndex + 1} of {teacherRequests.Count}\n\n" +
            $"Full name: {request.fullName}\n" +
            $"School email: {request.schoolEmail}\n" +
            $"Username: @{request.username}\n" +
            $"In-game name: {request.inGameName}");
    }

    private void RenderTeacherRequestTable()
    {
        int pendingCount = 0;
        int approvedCount = 0;
        int declinedCount = 0;
        foreach (TeacherReviewRequest request in teacherRequests)
        {
            if (IsTeacherStatus(request, "Pending"))
                pendingCount++;
            else if (IsTeacherStatus(request, "Rejected"))
                declinedCount++;
            else if (IsTeacherStatus(request, "AwaitingEmailConfirmation") ||
                     IsTeacherStatus(request, "Verified"))
                approvedCount++;
        }

        SetTeacherRequestCount(pendingRequestCountText, pendingCount, "PENDING REQUESTS");
        SetTeacherRequestCount(approvedAccountCountText, approvedCount, "APPROVED ACCOUNTS");
        SetTeacherRequestCount(declinedRequestCountText, declinedCount, "DECLINED REQUESTS");

        if (pendingRequestsTabBackground != null)
            pendingRequestsTabBackground.color = showAllTeacherRequests
                ? UnselectedChapterColor
                : SelectedChapterColor;
        if (allRequestsTabBackground != null)
            allRequestsTabBackground.color = showAllTeacherRequests
                ? SelectedChapterColor
                : UnselectedChapterColor;
        if (pendingRequestsTabText != null)
            pendingRequestsTabText.color = SelectedChapterTextColor;
        if (allRequestsTabText != null)
            allRequestsTabText.color = SelectedChapterTextColor;

        foreach (TeacherRequestRowView row in activeTeacherRows)
        {
            if (row != null)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
        }
        activeTeacherRows.Clear();

        int visibleCount = 0;
        foreach (TeacherReviewRequest request in teacherRequests)
        {
            if (!showAllTeacherRequests && !IsTeacherStatus(request, "Pending"))
                continue;

            TeacherRequestRowView row = Instantiate(teacherRequestRowTemplate, teacherTableContent);
            row.name = $"Teacher Request - {request.fullName}";
            row.gameObject.SetActive(true);
            row.Bind(request, ReviewTeacherRequest);
            row.SetInteractable(!isBusy);
            activeTeacherRows.Add(row);
            visibleCount++;
        }

        if (teacherTableEmptyText != null)
        {
            bool hasStatusMessage = !string.IsNullOrWhiteSpace(dashboardStatusMessage);
            teacherTableEmptyText.gameObject.SetActive(hasStatusMessage ||
                                                       (hasLoadedTeacherRequests && visibleCount == 0));
            teacherTableEmptyText.SetText(hasStatusMessage
                ? dashboardStatusMessage
                : showAllTeacherRequests
                    ? "No Teacher account requests have been received."
                    : "No pending Teacher account requests.");
        }

        ResizeTeacherApplicationsPanel(visibleCount);
    }

    private void SetTeacherRequestCount(TMP_Text text, int count, string label)
    {
        string value = hasLoadedTeacherRequests ? count.ToString() : "-";
        SetText(text, $"<size=34><b>{value}</b></size>\n<size=14>{label}</size>");
    }

    private void ResizeTeacherApplicationsPanel(int visibleRequestCount)
    {
        if (teacherTableContent?.parent?.parent is not RectTransform applicationsPanel)
            return;

        if (applicationsPanel.TryGetComponent(out LayoutElement applicationsLayout))
        {
            applicationsLayout.minHeight = 300f;
            applicationsLayout.preferredHeight = 420f;
            applicationsLayout.flexibleHeight = 1f;
            return;
        }

        Vector2 anchorMin = applicationsPanel.anchorMin;
        anchorMin.y = showAllTeacherRequests
            ? 0.045f
            : Mathf.Clamp(0.40f - visibleRequestCount * 0.09f, 0.045f, 0.22f);
        applicationsPanel.anchorMin = anchorMin;
    }

    private static bool IsTeacherStatus(TeacherReviewRequest request, string status)
    {
        return request != null && string.Equals(
            request.teacherVerificationStatus,
            status,
            StringComparison.OrdinalIgnoreCase);
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;
        backButton.interactable = !busy;
        teacherVerificationTabButton.interactable = !busy;
        globalAnalyticsTabButton.interactable = !busy;
        if (refreshGlobalAnalyticsButton != null)
            refreshGlobalAnalyticsButton.interactable = !busy;
        if (refreshTeachersButton != null)
            refreshTeachersButton.interactable = !busy;
        if (pendingRequestsTabButton != null)
            pendingRequestsTabButton.interactable = !busy;
        if (allRequestsTabButton != null)
            allRequestsTabButton.interactable = !busy;
        RenderTeacherRequest();
    }
}
