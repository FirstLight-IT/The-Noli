#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class GuestArrivalPlaytest
{
    public const string SessionKey = "TheNoli.Playtest.GuestArrival";
    public const string ChapterId = "chapter_1";
    private const string MissionId = "meet_new_guests";

    public static bool IsRequested => SessionState.GetBool(SessionKey, false);

    public static bool PrepareCheckpoint(ChapterDataSO chapter, ChapterSaveData data)
    {
        MissionInfoSO arrival = System.Array.Find(chapter.Missions, mission =>
            mission != null && mission.MissionId == MissionId);
        if (arrival == null || arrival.MissionStepPrefabs.Length == 0 ||
            arrival.MissionStepPrefabs[0] is not GuestArrivalMissionStep)
        {
            Debug.LogError("Guest Arrival playtest could not find the Chapter 1 arrival step.");
            return false;
        }

        // Use a walkable Sala point from Guevara's route, clear of the guests' entrance.
        if (!NPC.TryGetById("lieutenant_guevara", out NPC guevara) ||
            !guevara.TryGetComponent(out NPCFixedRoute route) ||
            !route.TryGetRoutePoints("leave_group", out Transform[] points) ||
            points.Length < 2 || points[^2] == null)
        {
            Debug.LogError("Guest Arrival playtest could not find its Sala checkpoint.");
            return false;
        }

        HashSet<MissionInfoSO> visited = new() { arrival };
        MarkPrerequisitesComplete(arrival, data.missions, visited);
        data.missions.Add(new MissionSaveData
        {
            missionId = arrival.MissionId,
            state = nameof(MissionState.InProgress)
        });
        data.checkpoint.hasPosition = true;
        data.checkpoint.sceneName = "Mansion";
        data.checkpoint.position.Set(points[^2].position);
        return true;
    }

    private static void MarkPrerequisitesComplete(
        MissionInfoSO mission, List<MissionSaveData> progress, HashSet<MissionInfoSO> visited)
    {
        if (mission.Prerequisites == null)
            return;

        foreach (MissionInfoSO prerequisite in mission.Prerequisites)
        {
            if (prerequisite == null || !visited.Add(prerequisite))
                continue;

            MarkPrerequisitesComplete(prerequisite, progress, visited);
            progress.Add(new MissionSaveData
            {
                missionId = prerequisite.MissionId,
                state = nameof(MissionState.Finished),
                currentStepIndex = prerequisite.MissionStepPrefabs?.Length ?? 0
            });
        }
    }
}
#endif
