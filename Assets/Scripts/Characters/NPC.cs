
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;


public class NPC : MonoBehaviour, IInteractable
{
    private static readonly Dictionary<string, NPC> NPCsById = new();
  
    internal static event Action<NPC> Registered;

    public static event Action<NPCInfoSO> OnNPCInteracted;
    public static event Action<NPCInfoSO> OnNPCUnlocked;
    public static event Action<Conversation> OnMissionConversationInteracted;
    
    public bool beenInteracted {get; private set;}
    public string NpcID => npcData != null ? npcData.NpcID : string.Empty;
    public int counter {get; private set;} = 0;

    [FormerlySerializedAs("NPCDialogueData")]
    [SerializeField] private NPCInfoSO npcData;

    [Header("Facing")]
    [Tooltip("Direction this NPC faces when it first appears and has no movement or interaction target.")]
    [SerializeField] private NPCFacingDirection defaultIdleDirection = NPCFacingDirection.South;

    [SerializeField] private GameObject interactionIcon;
    [SerializeField] private GameObject missionIcon;
    [SerializeField] private InteractableOutline interactionOutline;
    [Tooltip("Camera framing point used while this NPC is speaking. Falls back to the NPC root when unassigned.")]
    [SerializeField] private Transform dialogueCameraFocus;

    private readonly HashSet<MeetCharactersMissionStep> meetCharacterSteps = new();
    private NPCExclamationMarkers exclamationMarkers;
    private Conversation activeMissionConversation;
    private string registeredNpcID;
    private bool interactionEnabled = true;

    public bool IsInteractionEnabled => interactionEnabled;
    public Transform DialogueCameraFocus => dialogueCameraFocus != null
        ? dialogueCameraFocus
        : transform;

    void Awake()
    {
        GetComponent<NPCMover>()?.SetDefaultFacing(defaultIdleDirection);

        if (interactionOutline == null)
            interactionOutline = GetComponent<InteractableOutline>();

        if (interactionOutline == null)
            interactionOutline = gameObject.AddComponent<InteractableOutline>();

        if (interactionIcon != null)
            interactionIcon.SetActive(false);

        if (missionIcon != null)
            exclamationMarkers = missionIcon.GetComponent<NPCExclamationMarkers>();

        RefreshMissionMarker();
    }

    void OnEnable()
    {
        if (npcData == null)
        {
            Debug.LogError($"{gameObject.name} needs NPC Dialogue Data before it can register for missions.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(NpcID))
        {
            Debug.LogError($"The NPC Data on {gameObject.name} needs an NPC ID.", npcData);
            return;
        }

        if (NPCsById.TryGetValue(NpcID, out NPC existingNPC) && existingNPC != this)
        {
            Debug.LogError($"Duplicate NPC ID '{NpcID}' on {gameObject.name}.", this);
            return;
        }

        registeredNpcID = NpcID;
        NPCsById[registeredNpcID] = this;
        beenInteracted = JournalUnlockRegistry.IsUnlocked("characters", NpcID);
        Registered?.Invoke(this);
    }

    void OnDisable()
    {
        if (!string.IsNullOrEmpty(registeredNpcID) &&
            NPCsById.TryGetValue(registeredNpcID, out NPC registeredNPC) &&
            registeredNPC == this)
        {
            NPCsById.Remove(registeredNpcID);
        }

        registeredNpcID = null;
    }

    public static bool TryGetById(string id, out NPC npc)
    {
        return NPCsById.TryGetValue(id, out npc);
    }

    public void AssignMissionConversation(Conversation conversation)
    {
        activeMissionConversation = conversation;
        RefreshMissionMarker();
    }

    public void ClearMissionConversation(Conversation expectedConversation = null)
    {
        if (expectedConversation != null && activeMissionConversation != expectedConversation)
            return;

        activeMissionConversation = null;
        RefreshMissionMarker();
    }

    internal void SetMeetCharacterTarget(MeetCharactersMissionStep step, bool visible)
    {
        bool changed = visible ? meetCharacterSteps.Add(step) : meetCharacterSteps.Remove(step);
        if (changed)
            RefreshMissionMarker();
    }

    private void RefreshMissionMarker()
    {
        if (exclamationMarkers == null)
        {
            if (missionIcon != null)
                missionIcon.SetActive(activeMissionConversation != null);
            return;
        }

        NPCExclamationMarkers.Marker marker = NPCExclamationMarkers.Marker.None;
        if (interactionEnabled && activeMissionConversation != null)
            marker = NPCExclamationMarkers.Marker.Mission;
        else if (interactionEnabled && meetCharacterSteps.Count > 0)
            marker = NPCExclamationMarkers.Marker.MeetCharacter;

        exclamationMarkers.Show(marker);
    }

    public void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;
        RefreshMissionMarker();

        if (interactionEnabled)
            return;

        showIcon(false);
        showHighlight(false);
    }


    #region IInteractiable Functions

        public void interact()
        {
            if (!interactionEnabled)
                return;

            if(!beenInteracted)
                setInteracted();

            if (activeMissionConversation != null)
            {
                OnMissionConversationInteracted?.Invoke(activeMissionConversation);
                return;
            }

            if(npcData == null)
                return;

            OnNPCInteracted ?.Invoke(npcData);

        }

        public void showIcon(bool visible)
        {
            // NPCs remain interactable without showing the nearby "E" prompt.
            if (interactionIcon != null && interactionIcon.activeSelf)
                interactionIcon.SetActive(false);
        }

        public void showHighlight(bool visible)
        {
            interactionOutline?.SetHighlighted(visible);
        }

        public void setInteracted()
        {
            if (beenInteracted)
                return;

            beenInteracted = true;
            JournalUnlockRegistry.Unlock("characters", NpcID);
            OnNPCUnlocked?.Invoke(npcData);
        }

        public bool canInteract() => interactionEnabled;

        public int incrementCounter()
        {
            if (!beenInteracted)
            {
                counter++; 
            }
                
            return counter;
        }

    #endregion

}
