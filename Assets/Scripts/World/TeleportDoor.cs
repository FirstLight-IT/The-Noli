using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class TeleportDoor : MonoBehaviour
{
    private const string DefaultLockedDialogue = "I really shouldn't be snooping around right now.";
    private const string DefaultLockedDialogueFilipino = "Hindi muna ako dapat mag-usisa rito.";

    [Header("Teleport Settings")]
    [SerializeField] private Transform destination;
    [SerializeField, Min(0f)] private float teleportCooldown = 0.35f;

    [Header("NPC Teleport Settings")]
    [Tooltip("Optional NPC-only landing point. This does not change the player's Destination.")]
    [SerializeField] private Transform npcDestination;

    [Header("Mission Lock")]
    [Tooltip("Unlock as soon as this mission starts.")]
    [SerializeField] private MissionInfoSO unlockWhenMissionStarts;
    [Tooltip("When assigned, the door unlocks only during the final step of this mission. A mission trigger can handle passage when the destination is empty.")]
    [SerializeField] private MissionInfoSO unlockOnFinalStepOfMission;
    [Tooltip("The door also unlocks when any mission in this list has started.")]
    [SerializeField] private MissionInfoSO[] additionalUnlockWhenAnyMissionStarts = new MissionInfoSO[0];
    [SerializeField, TextArea] private string lockedDialogue = DefaultLockedDialogue;
    [Tooltip("Filipino translation of this door's custom locked dialogue.")]
    [SerializeField, TextArea] private string lockedDialogueFilipino;
    [SerializeField, Min(0f)] private float lockedDialogueCooldown = 1f;

    private static float nextPlayerTeleportTime;
    private float nextLockedDialogueTime;

    private void Reset()
    {
        Collider2D doorCollider = GetComponent<Collider2D>();
        doorCollider.isTrigger = true;
    }

    private void OnValidate()
    {
        Collider2D doorCollider = GetComponent<Collider2D>();

        if (doorCollider != null)
        {
            doorCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (destination == null && unlockOnFinalStepOfMission == null)
        {
            return;
        }

        Rigidbody2D enteringBody = other.attachedRigidbody;

        if (enteringBody == null ||
            !enteringBody.CompareTag("Player") ||
            other.isTrigger ||
            ScreenFade.IsTransitioning || GuestArrivalMissionStep.IsArrivalPlaying)
        {
            return;
        }

        if (Time.time < nextPlayerTeleportTime)
        {
            return;
        }

        if (IsLocked())
        {
            ShowLockedDialogue();
            return;
        }

        if (destination == null)
            return;

        nextPlayerTeleportTime = Time.time + teleportCooldown;

        if (ScreenFade.Instance != null &&
            ScreenFade.Instance.BeginTransition(() => TeleportPlayer(enteringBody)))
        {
            return;
        }

        TeleportPlayer(enteringBody);
    }

    public Transform NPCLandingPoint => npcDestination != null ? npcDestination : destination;

    public bool TeleportNPC(NPCMover mover)
    {
        if (mover == null)
            return false;

        Rigidbody2D npcBody = mover.GetComponent<Rigidbody2D>();

        Transform npcLandingPoint = NPCLandingPoint;
        if (npcBody == null || npcLandingPoint == null)
            return false;

        Teleport(npcBody, npcLandingPoint);
        mover.NotifyTeleported(npcLandingPoint);
        return true;
    }

    private bool IsLocked()
    {
        MissionController missionController = MissionController.Instance;
        if (unlockOnFinalStepOfMission != null)
        {
            return missionController == null ||
                   missionController.GetMissionState(unlockOnFinalStepOfMission.MissionId) != MissionState.InProgress ||
                   missionController.ActiveMissionStepIndex != unlockOnFinalStepOfMission.MissionStepPrefabs.Length - 1;
        }

        bool hasPrimaryUnlockMission = unlockWhenMissionStarts != null;
        bool hasAdditionalUnlockMission = false;

        if (additionalUnlockWhenAnyMissionStarts != null)
        {
            foreach (MissionInfoSO mission in additionalUnlockWhenAnyMissionStarts)
            {
                if (mission != null)
                {
                    hasAdditionalUnlockMission = true;
                    break;
                }
            }
        }

        if (!hasPrimaryUnlockMission && !hasAdditionalUnlockMission)
            return false;

        if (missionController == null)
            return true;

        if (hasPrimaryUnlockMission && missionController.HasMissionStarted(unlockWhenMissionStarts))
            return false;

        if (additionalUnlockWhenAnyMissionStarts != null)
        {
            foreach (MissionInfoSO mission in additionalUnlockWhenAnyMissionStarts)
            {
                if (mission != null && missionController.HasMissionStarted(mission))
                    return false;
            }
        }

        return true;
    }

    private void ShowLockedDialogue()
    {
        if (Time.time < nextLockedDialogueTime)
            return;

        DialogueController dialogueController = DialogueController.Instance;
        NPCInfoSO speaker = PlayerCharacter.Instance != null
            ? PlayerCharacter.Instance.CurrentCharacter
            : null;

        if (dialogueController == null ||
            !dialogueController.ShowCharacterLine(speaker, GetLockedDialogue()))
        {
            return;
        }

        nextLockedDialogueTime = Time.time + lockedDialogueCooldown;
    }

    private string GetLockedDialogue()
    {
        if (GameLanguage.CurrentCode != "fil")
            return lockedDialogue;

        if (!string.IsNullOrWhiteSpace(lockedDialogueFilipino))
            return lockedDialogueFilipino;

        return lockedDialogue == DefaultLockedDialogue ? DefaultLockedDialogueFilipino : lockedDialogue;
    }

    private static void Teleport(Rigidbody2D body, Transform landingPoint)
    {
        if (body == null || landingPoint == null)
        {
            return;
        }

        body.linearVelocity = Vector2.zero;
        body.position = landingPoint.position;
        Physics2D.SyncTransforms();
    }

    private void TeleportPlayer(Rigidbody2D playerBody)
    {
        Teleport(playerBody, destination);
        SaveGameManager.RecordPlayerDoorTransition();
    }

    private void OnDrawGizmosSelected()
    {
        if (destination == null)
        {
            return;
        }

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Gizmos.DrawLine(transform.position, destination.position);
        Gizmos.DrawWireSphere(destination.position, 0.2f);
    }
}
