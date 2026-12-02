using System.Collections.Generic;
using UnityEngine;

public class MeetCharactersMissionStep : MissionStep
{
    [System.Serializable]
    private struct CharacterTarget
    {
        [SerializeField] public string npcId;
        [SerializeField] public string displayName;
    }

    [Header("Meet Characters Step")]
    [SerializeField] private CharacterTarget[] characters = new CharacterTarget[0];

    private readonly HashSet<string> targetNpcIds = new();
    private readonly HashSet<string> metNpcIds = new();
    private readonly HashSet<NPC> markedNpcs = new();

    public override string JournalDescription => BuildCharacterList(includeMetCharacters: true);

    void OnEnable()
    {
        NPC.OnNPCInteracted += HandleNpcInteracted;
        NPC.Registered += RefreshCharacterMarker;
        RefreshCharacterMarkers();
    }

    void OnDisable()
    {
        NPC.OnNPCInteracted -= HandleNpcInteracted;
        NPC.Registered -= RefreshCharacterMarker;

        foreach (NPC npc in markedNpcs)
        {
            if (npc != null)
                npc.SetMeetCharacterTarget(this, false);
        }

        markedNpcs.Clear();
    }

    protected override void OnStepActivated()
    {
        if (characters == null || characters.Length == 0)
        {
            FailStep("Meet characters step has no character targets.");
            return;
        }

        foreach (CharacterTarget character in characters)
        {
            if (string.IsNullOrWhiteSpace(character.npcId))
            {
                FailStep("Every meet characters target needs an NPC ID.");
                return;
            }

            if (!targetNpcIds.Add(character.npcId))
            {
                FailStep($"Meet characters step contains duplicate NPC ID '{character.npcId}'.");
                return;
            }
        }

        // Journal discoveries are permanent across chapter replays, but this
        // collection represents conversations in the current chapter attempt.
        // Continue/load restores it through RestoreProgress instead.

        RefreshProgressAndCompleteIfReady();
    }

    public override MissionStepProgressSaveData CaptureProgress()
    {
        MissionStepProgressSaveData progress = new();
        progress.completedTargetIds.AddRange(metNpcIds);
        progress.Normalize();
        return progress;
    }

    protected override void RestoreProgress(MissionStepProgressSaveData savedProgress)
    {
        if (savedProgress?.completedTargetIds != null)
        {
            foreach (string npcId in savedProgress.completedTargetIds)
            {
                if (targetNpcIds.Contains(npcId))
                    metNpcIds.Add(npcId);
            }
        }

        RefreshProgressAndCompleteIfReady();
    }

    private void HandleNpcInteracted(NPCInfoSO dialogueData)
    {
        if (dialogueData == null ||
            !targetNpcIds.Contains(dialogueData.NpcID) ||
            !metNpcIds.Add(dialogueData.NpcID))
        {
            return;
        }

        RefreshProgressAndCompleteIfReady();
    }

    private void RefreshProgressAndCompleteIfReady()
    {
        RefreshCharacterMarkers();
        UpdateProgressObjective();

        if (metNpcIds.Count == targetNpcIds.Count)
            FinishStep();
    }

    private void RefreshCharacterMarkers()
    {
        foreach (string npcId in targetNpcIds)
        {
            if (NPC.TryGetById(npcId, out NPC npc))
                RefreshCharacterMarker(npc);
        }
    }

    private void RefreshCharacterMarker(NPC npc)
    {
        if (!targetNpcIds.Contains(npc.NpcID))
            return;

        if (metNpcIds.Contains(npc.NpcID))
        {
            if (markedNpcs.Remove(npc))
                npc.SetMeetCharacterTarget(this, false);
        }
        else if (markedNpcs.Add(npc))
        {
            npc.SetMeetCharacterTarget(this, true);
        }
    }

    private void UpdateProgressObjective()
    {
        UpdateObjective(BuildCharacterList(includeMetCharacters: false));
    }

    private string BuildCharacterList(bool includeMetCharacters)
    {
        List<string> names = new();

        if (characters != null)
        {
            foreach (CharacterTarget character in characters)
            {
                if (includeMetCharacters || !metNpcIds.Contains(character.npcId))
                    names.Add($"• {character.displayName}");
            }
        }

        return names.Count == 0
            ? ObjectiveDescription
            : $"{ObjectiveDescription}\n{string.Join("\n", names)}";
    }
}
