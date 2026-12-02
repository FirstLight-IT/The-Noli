using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

[Serializable]
public class AmbientArtifactHint
{
    [SerializeField] private ArtifactInfoSO artifact;
    [SerializeField, Min(1)] private int passesRequired = 8;

    [NonSerialized] public int passCount;
    [NonSerialized] public bool isReady;
    [NonSerialized] public Artifact triggeringPlacement;

    public ArtifactInfoSO Artifact => artifact;
    public int PassesRequired => passesRequired;

    public void ResetProgress()
    {
        passCount = 0;
        isReady = false;
        triggeringPlacement = null;
    }
}

public class AmbientNPC : MonoBehaviour, IInteractable
{
    public static bool IsHintCameraPanning { get; private set; }
    public static event Action<AmbientNPCInfoSO, string> OnAmbientDialogueFinished;

    [Header("Interaction")]
    [SerializeField] private bool interactionEnabled = true;
    [SerializeField] private AmbientNPCInfoSO npcData;
    [SerializeField, Tooltip(
        "Optional stable ID for missions that count individual ambient NPC placements. " +
        "When blank, the NPC's scene hierarchy path is used.")]
    private string missionIdentity;
    [SerializeField] private AmbientArtifactHint[] artifactHints;
    [SerializeField] private GameObject interactionIcon;
    [SerializeField] private GameObject exclamationIcon;
    [SerializeField] private InteractableOutline interactionOutline;
    [Tooltip("Camera framing point used while this NPC is speaking. Falls back to the NPC root when unassigned.")]
    [SerializeField] private Transform dialogueCameraFocus;

    [Header("Facing")]
    [Tooltip("Direction this ambient NPC faces when it first appears and has no movement or interaction target.")]
    [SerializeField] private NPCFacingDirection defaultIdleDirection = NPCFacingDirection.South;

    [Header("Artifact Hint Camera")]
    [SerializeField, Min(0.1f)] private float hintPanDuration = 1.5f;
    [SerializeField, Min(0f)] private float hintFocusHoldDuration = 0.25f;
    [SerializeField, Min(0.1f)] private float hintReturnDuration = 0.75f;

    private NPCExclamationMarkers exclamationMarkers;
    private AmbientArtifactHint activeHint;
    private int nextDialogueVariation;
    private CinemachineCamera hintCamera;
    private Transform originalCameraFollow;
    private GameObject hintCameraTarget;
    private NPCMultiRoomPatrol multiRoomPatrol;

    public bool IsInteractionEnabled => interactionEnabled;
    public Transform DialogueCameraFocus => dialogueCameraFocus != null
        ? dialogueCameraFocus
        : transform;

    private void Awake()
    {
        GetComponent<NPCMover>()?.SetDefaultFacing(defaultIdleDirection);
        multiRoomPatrol = GetComponent<NPCMultiRoomPatrol>();

        if (interactionOutline == null)
            interactionOutline = GetComponent<InteractableOutline>();

        if (interactionEnabled && interactionOutline == null)
            interactionOutline = gameObject.AddComponent<InteractableOutline>();

        if (interactionIcon != null)
            interactionIcon.SetActive(false);

        if (!interactionEnabled)
        {
            showIcon(false);
            showHighlight(false);
        }

        if (exclamationIcon != null)
            exclamationMarkers = exclamationIcon.GetComponent<NPCExclamationMarkers>();

        SetHintIcon(false);
    }

    private void OnEnable()
    {
        Artifact.OnArtifactPassed += HandleArtifactPassed;
        Artifact.OnArtifactUnlocked += HandleArtifactDiscovered;

        if (multiRoomPatrol != null)
            multiRoomPatrol.RoomChanged += HandleRoomChanged;
    }

    private void OnDisable()
    {
        Artifact.OnArtifactPassed -= HandleArtifactPassed;
        Artifact.OnArtifactUnlocked -= HandleArtifactDiscovered;

        if (multiRoomPatrol != null)
            multiRoomPatrol.RoomChanged -= HandleRoomChanged;

        RestoreHintCameraImmediately();
    }

    private void HandleArtifactPassed(Artifact placement)
    {
        ArtifactInfoSO artifact = placement != null ? placement.ArtifactData : null;
        if (!interactionEnabled || artifact == null || artifactHints == null)
            return;

        foreach (AmbientArtifactHint hint in artifactHints)
        {
            if (hint == null || hint.Artifact != artifact || hint.isReady)
                continue;

            hint.passCount++;
            if (hint.passCount < hint.PassesRequired)
                continue;

            hint.triggeringPlacement = placement;
            hint.isReady = true;
            SelectReadyHint();
        }
    }

    private void HandleArtifactDiscovered(ArtifactInfoSO artifact)
    {
        if (artifact == null || artifactHints == null)
            return;

        foreach (AmbientArtifactHint hint in artifactHints)
        {
            if (hint == null || hint.Artifact != artifact)
                continue;

            hint.ResetProgress();
        }

        SelectReadyHint();
    }

    private void SelectReadyHint()
    {
        activeHint = null;

        if (!interactionEnabled)
        {
            SetHintIcon(false);
            return;
        }

        if (artifactHints != null)
        {
            foreach (AmbientArtifactHint hint in artifactHints)
            {
                if (hint != null && hint.isReady && IsHintInCurrentRoom(hint))
                {
                    activeHint = hint;
                    break;
                }
            }
        }

        SetHintIcon(activeHint != null);
    }

    private void HandleRoomChanged(string roomID)
    {
        SelectReadyHint();
    }

    private bool IsHintInCurrentRoom(AmbientArtifactHint hint)
    {
        if (hint?.Artifact == null)
            return false;

        // Static ambient NPCs are placed in their configured hint room. Moving
        // NPCs must be settled in the artifact's room before offering the hint.
        if (multiRoomPatrol == null)
            return true;

        return !string.IsNullOrWhiteSpace(multiRoomPatrol.CurrentRoomID) &&
               string.Equals(
                   multiRoomPatrol.CurrentRoomID,
                   hint.Artifact.RoomID,
                   StringComparison.OrdinalIgnoreCase);
    }

    public void interact()
    {
        if (!interactionEnabled || DialogueController.Instance == null || npcData == null)
            return;

        if (activeHint != null)
        {
            if (!IsHintCameraPanning)
                StartCoroutine(ShowHintWithCameraPan(activeHint));
            return;
        }

        string activeMissionId = MissionController.Instance?.ActiveMissionInfo?.MissionId;
        string[] missionDialogue = GetNextDialogue(
            npcData.GetMissionDialogueVariations(activeMissionId));
        if (missionDialogue != null)
        {
            DialogueController.Instance.ShowAmbientDialogue(
                npcData,
                missionDialogue,
                () => NotifyDialogueFinished(),
                DialogueCameraFocus);
            return;
        }

        string[] dialogue = GetNextDialogue(npcData.DialogueVariations);
        if (dialogue != null)
        {
            DialogueController.Instance.ShowAmbientDialogue(
                npcData,
                dialogue,
                () => NotifyDialogueFinished(),
                DialogueCameraFocus);
        }
    }

    private string[] GetNextDialogue(NPCDialogueSequence[] variations)
    {
        if (variations == null || variations.Length == 0)
            return null;

        // Skip empty Inspector entries without preventing the NPC from speaking.
        for (int offset = 0; offset < variations.Length; offset++)
        {
            int index = (nextDialogueVariation + offset) % variations.Length;
            string[] lines = variations[index]?.lines;

            if (lines == null || lines.Length == 0)
                continue;

            nextDialogueVariation = (index + 1) % variations.Length;
            return lines;
        }

        return null;
    }

    private void FinishHint(AmbientArtifactHint hint)
    {
        hint.ResetProgress();
        SelectReadyHint();
    }

    private IEnumerator ShowHintWithCameraPan(AmbientArtifactHint hint)
    {
        if (hint?.Artifact == null)
            yield break;

        Artifact artifact = hint.triggeringPlacement;
        if ((artifact == null || !artifact.isActiveAndEnabled) &&
            !Artifact.TryGetByIdInRoom(hint.Artifact.ArtifactID, hint.Artifact.RoomID, out artifact))
        {
            ShowHintDialogueWithoutPan(hint);
            yield break;
        }

        // A previous conversation may still be easing back to the player.
        // Release that temporary follow target before the artifact pan takes ownership.
        DialogueController.Instance?.ReleaseSpeakerCameraFocus();
        hintCamera = GetActiveHintCamera();
        if (hintCamera == null || hintCamera.Follow == null)
        {
            Debug.LogWarning(
                $"{gameObject.name} could not pan to {artifact.gameObject.name} because the " +
                "main camera has no active CinemachineCamera with a Follow target.",
                this);
            ShowHintDialogueWithoutPan(hint);
            yield break;
        }

        IsHintCameraPanning = true;
        originalCameraFollow = hintCamera.Follow;
        hintCameraTarget = new GameObject("Artifact Hint Camera Target");
        hintCameraTarget.hideFlags = HideFlags.HideAndDontSave;
        hintCameraTarget.transform.position = originalCameraFollow.position;
        hintCamera.Follow = hintCameraTarget.transform;

        yield return MoveHintCameraTarget(
            hintCameraTarget.transform.position,
            artifact.transform.position,
            hintPanDuration);

        if (hintFocusHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(hintFocusHoldDuration);

        bool dialogueStarted = DialogueController.Instance != null &&
            DialogueController.Instance.ShowAmbientDialogue(
                npcData,
                hint.Artifact.HintDialogueLines,
                () =>
                {
                    NotifyDialogueFinished();
                    StartCoroutine(ReturnFromHint(hint, true));
                },
                transform,
                false);

        if (!dialogueStarted)
            yield return ReturnFromHint(hint, false);
    }

    private void ShowHintDialogueWithoutPan(AmbientArtifactHint hint)
    {
        if (hint?.Artifact == null || DialogueController.Instance == null)
            return;

        DialogueController.Instance.ShowAmbientDialogue(
            npcData,
            hint.Artifact.HintDialogueLines,
            () =>
            {
                NotifyDialogueFinished();
                FinishHint(hint);
            },
            transform,
            false);
    }

    private void NotifyDialogueFinished()
    {
        if (npcData != null)
            OnAmbientDialogueFinished?.Invoke(npcData, MissionIdentity);
    }

    public string MissionIdentity
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(missionIdentity))
                return missionIdentity.Trim();

            string npcId = string.IsNullOrWhiteSpace(npcData?.NpcID)
                ? gameObject.name
                : npcData.NpcID.Trim();
            return $"{npcId}:{BuildHierarchyPath(transform)}";
        }
    }

    private static string BuildHierarchyPath(Transform current)
    {
        if (current == null)
            return string.Empty;

        string path = current.name;
        while (current.parent != null)
        {
            current = current.parent;
            path = $"{current.name}/{path}";
        }

        return path;
    }

    private IEnumerator ReturnFromHint(AmbientArtifactHint hint, bool finishHint)
    {
        if (hintCameraTarget != null && originalCameraFollow != null)
        {
            yield return MoveHintCameraTarget(
                hintCameraTarget.transform.position,
                originalCameraFollow.position,
                hintReturnDuration);
        }

        RestoreHintCameraImmediately();

        if (finishHint)
            FinishHint(hint);
    }

    private IEnumerator MoveHintCameraTarget(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration && hintCameraTarget != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
            hintCameraTarget.transform.position = Vector3.LerpUnclamped(from, to, easedProgress);
            yield return null;
        }

        if (hintCameraTarget != null)
            hintCameraTarget.transform.position = to;
    }

    private static CinemachineCamera GetActiveHintCamera()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null ||
            !mainCamera.TryGetComponent(out CinemachineBrain brain))
        {
            return null;
        }

        if (brain.ActiveVirtualCamera is CinemachineCameraManagerBase managerCamera)
            return managerCamera.LiveChild as CinemachineCamera;

        return brain.ActiveVirtualCamera as CinemachineCamera;
    }

    private void RestoreHintCameraImmediately()
    {
        if (hintCamera != null && originalCameraFollow != null)
            hintCamera.Follow = originalCameraFollow;

        if (hintCameraTarget != null)
            Destroy(hintCameraTarget);

        hintCamera = null;
        originalCameraFollow = null;
        hintCameraTarget = null;
        IsHintCameraPanning = false;
    }

    public void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;

        if (interactionEnabled)
        {
            if (interactionOutline == null)
                interactionOutline = GetComponent<InteractableOutline>();

            if (interactionOutline == null)
                interactionOutline = gameObject.AddComponent<InteractableOutline>();

            SelectReadyHint();
            return;
        }

        bool wasHandlingHintCamera = hintCamera != null || hintCameraTarget != null;
        StopAllCoroutines();
        activeHint = null;
        showIcon(false);
        showHighlight(false);
        SetHintIcon(false);

        if (wasHandlingHintCamera)
            RestoreHintCameraImmediately();
    }

    public void showIcon(bool visible)
    {
        // Ambient NPCs remain interactable without showing the nearby "E" prompt.
        if (interactionIcon != null && interactionIcon.activeSelf)
            interactionIcon.SetActive(false);
    }

    public void showHighlight(bool visible) =>
        interactionOutline?.SetHighlighted(interactionEnabled && visible);
    public void setInteracted() { }
    public bool canInteract() => interactionEnabled;
    public int incrementCounter() => 0;

    private void SetHintIcon(bool visible)
    {
        bool showHint = interactionEnabled && visible;
        if (exclamationMarkers != null)
        {
            exclamationMarkers.Show(showHint
                ? NPCExclamationMarkers.Marker.ArtifactHint
                : NPCExclamationMarkers.Marker.None);
        }
        else if (exclamationIcon != null)
        {
            exclamationIcon.SetActive(showHint);
        }
    }
}
