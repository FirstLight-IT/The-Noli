using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public static class ClassroomProgressSyncService
{
    private static readonly Dictionary<string, (
        string json, TaskCompletionSource<ClassroomActionResponse> completion)> PendingByRoom =
        new(StringComparer.Ordinal);
    private static readonly HashSet<string> RunningRooms = new(StringComparer.Ordinal);

    public static void Queue(string roomId, GameSaveData saveData)
    {
        if (Application.internetReachability == NetworkReachability.NotReachable ||
            string.IsNullOrWhiteSpace(roomId) || saveData == null ||
            !PlayerSession.IsSignedIn ||
            string.IsNullOrWhiteSpace(PlayerSession.AccountId))
        {
            return;
        }

        ClassroomProgressSubmission submission = CreateSubmission(roomId, saveData);
        if (submission.chapters.Count == 0)
            return;

        _ = EnqueueAsync(submission);
    }

    public static Task<ClassroomActionResponse> SubmitSavedProgressAsync(string roomId)
    {
        if (!PlayerSession.IsSignedIn || string.IsNullOrWhiteSpace(PlayerSession.AccountId))
            throw new InvalidOperationException("Sign in to submit classroom analytics.");

        if (Application.internetReachability == NetworkReachability.NotReachable)
            throw new InvalidOperationException("Connect to the internet to submit classroom analytics.");

        string directory = SaveStorageScope.GetClassroomSaveDirectory(
            Application.persistentDataPath, PlayerSession.AccountId, roomId);
        SaveFileService save = new(directory, SaveFileService.MinimumSlotNumber);
        if (!save.HasAnySaveFiles())
            throw new InvalidOperationException("Play this classroom before submitting analytics.");

        if (!save.TryLoad(out GameSaveData saveData, out string error))
        {
            Debug.LogWarning($"Classroom save could not be read: {error}");
            throw new InvalidOperationException("The classroom save could not be read.");
        }

        ClassroomProgressSubmission submission = CreateSubmission(roomId, saveData);
        if (submission.chapters.Count == 0)
            throw new InvalidOperationException("Complete a classroom chapter before submitting analytics.");

        return EnqueueAsync(submission);
    }

    private static Task<ClassroomActionResponse> EnqueueAsync(
        ClassroomProgressSubmission submission)
    {
        string roomId = submission.roomId;
        var completion = PendingByRoom.TryGetValue(roomId, out var pending)
            ? pending.completion
            : new TaskCompletionSource<ClassroomActionResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        PendingByRoom[roomId] = (JsonUtility.ToJson(submission), completion);

        if (RunningRooms.Add(roomId))
            _ = DrainAsync(roomId);

        return completion.Task;
    }

    private static ClassroomProgressSubmission CreateSubmission(
        string roomId,
        GameSaveData saveData)
    {
        saveData.Normalize();
        ClassroomProgressSubmission submission = new()
        {
            roomId = roomId.Trim(),
            accountId = PlayerSession.AccountId,
            playthroughId = saveData.playthroughId?.Trim() ?? string.Empty
        };

        foreach (ChapterSaveData chapter in saveData.chapters)
        {
            if (chapter == null || string.IsNullOrWhiteSpace(chapter.chapterId))
                continue;

            OfficialChapterAnalyticsSaveData official = chapter.officialAnalytics;
            if (official?.isRecorded != true || !official.hasEngagementScore)
                continue;

            submission.chapters.Add(new ClassroomChapterAnalyticsSubmission
            {
                chapterId = chapter.chapterId.Trim(),
                recordedAtUtc = official.recordedAtUtc?.Trim() ?? string.Empty,
                quizScore = Math.Max(0, official.quizScore),
                quizMaxScore = Math.Max(0, official.quizMaxScore),
                quizScoreRatePercent = Math.Clamp(
                    official.quizScoreRatePercent, 0d, 100d),
                hasEngagementScore = true,
                engagementRatePercent = Math.Clamp(
                    official.engagementRatePercent, 0d, 100d),
                dialogueSkipRatePercent = Math.Clamp(
                    official.dialogueSkipRatePercent, 0d, 100d),
                artifactDiscoveryRatePercent = Math.Clamp(
                    official.artifactDiscoveryRatePercent, 0d, 100d),
                hasArtifactDiscoveryDetails = official.hasArtifactDiscoveryDetails,
                discoveredArtifactIds = new List<string>(
                    official.discoveredArtifactIds ?? new List<string>()),
                playTimeSeconds = Math.Max(0d, official.playTimeSeconds)
            });
        }

        submission.chapters.Sort((left, right) => string.Compare(
            left.chapterId,
            right.chapterId,
            StringComparison.Ordinal));
        return submission;
    }

    private static async Task DrainAsync(string roomId)
    {
        try
        {
            while (PendingByRoom.Remove(roomId, out var pending))
            {
                ClassroomActionResponse response;
                try
                {
                    response = await ClassroomService.SubmitProgressAsync(roomId, pending.json);
                }
                catch (Exception exception)
                {
                    response = new ClassroomActionResponse { error = exception.Message };
                }

                pending.completion.SetResult(response);
                if (!response.success)
                    Debug.LogWarning(response.error);
            }
        }
        finally
        {
            RunningRooms.Remove(roomId);
        }
    }
}
