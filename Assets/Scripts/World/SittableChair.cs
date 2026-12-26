using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(1100)]
public sealed class SittableChair : MonoBehaviour, IInteractable
{
    private const string CharacterSeatPointName = "SeatPoint";
    private const string NorthCharacterSeatPointName = "SeatPointNorth";
    private static readonly int IsSittingHash = Animator.StringToHash("isSitting");
    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int LastInputXHash = Animator.StringToHash("lastInputX");
    private static readonly int LastInputYHash = Animator.StringToHash("lastInputY");

    [Header("Snap Points")]
    [SerializeField] private Transform seatAnchor;
    [SerializeField] private Transform exitAnchor;
    [SerializeField, HideInInspector] private bool backFacingChair;

    [Header("Orientation")]
    [Tooltip("The chair artwork and anchors that should be mirrored together.")]
    [SerializeField] private Transform mirrorRoot;
    [Tooltip("Mirrors the chair, its anchors, the seated facing, and the selected occupant seat point's X offset.")]
    [SerializeField] private bool mirrorChair;

    [Header("Chair Layers")]
    [Tooltip("The complete, uncut chair sprite that stays behind the character.")]
    [SerializeField] private SpriteRenderer originalChair;
    [Tooltip("Optional foreground piece used by backward-facing chairs.")]
    [SerializeField] private SpriteRenderer backOverlay;
    [Tooltip("Optional second foreground piece used by backward-facing chairs.")]
    [SerializeField] private SpriteRenderer sideOverlay;

    [Header("Relative Sorting")]
    [SerializeField] private int characterOrderOffset = 1;
    [SerializeField] private int backOverlayOrderOffset = 2;
    [SerializeField] private int sideOverlayOrderOffset = 3;

    [Header("Player Interaction")]
    [SerializeField] private bool allowPlayerInteraction = true;
    [Tooltip("The chair's floor collider used to measure how close the player is.")]
    [SerializeField] private Collider2D interactionFootprint;
    [Tooltip("Maximum gap between the player and the chair's floor collider, in world units.")]
    [SerializeField, Min(0f)] private float playerInteractionReach = 0.25f;
    [Tooltip("Optional prompt shown while the player can use this chair.")]
    [SerializeField] private GameObject interactionIcon;
    [SerializeField] private InteractableOutline interactionOutline;

    private readonly List<RendererState> occupantRendererStates = new();
    private readonly List<BehaviourState> occupantSortingStates = new();

    private Transform occupant;
    private Transform occupantSeatPoint;
    private Rigidbody2D occupantBody;
    private RigidbodyConstraints2D previousBodyConstraints;
    private NPCMover occupantNPCMover;
    private PlayerMovement occupantPlayerMovement;
    private Animator occupantAnimator;
    private NPCFacingDirection occupantSittingFacing;
    private bool npcMoverWasEnabled;
    private bool playerMovementWasEnabled;
    private int occupantMaximumRelativeOrder;

    public Transform SeatAnchor => seatAnchor;
    public Transform ExitAnchor => exitAnchor;
    public Transform Occupant => occupant;
    public NPCFacingDirection SittingFacing => GetEffectiveSittingFacing();
    public bool IsOccupied => occupant != null;
    public int SortOrderSpan
    {
        get
        {
            int highestOffset = GetOccupantTopOffset();
            GetEffectiveOverlayOffsets(out int effectiveBackOffset, out int effectiveSideOffset);

            if (backOverlay != null && backOverlay.enabled)
                highestOffset = Mathf.Max(highestOffset, effectiveBackOffset);
            if (sideOverlay != null && sideOverlay.enabled)
                highestOffset = Mathf.Max(highestOffset, effectiveSideOffset);

            return Mathf.Max(1, highestOffset + 1);
        }
    }
    public static SittableChair ActivePlayerSeat { get; private set; }

    private void Awake()
    {
        ApplyMirror();

        // Keep the cut foreground pieces previewing in the correct order while
        // arranging backward-facing chairs and seated NPCs in the editor.
        if (!Application.isPlaying)
        {
            ApplyLayering();
            return;
        }

        if (interactionOutline == null)
            interactionOutline = GetComponent<InteractableOutline>();

        if (interactionOutline == null)
            interactionOutline = gameObject.AddComponent<InteractableOutline>();

        if (interactionIcon != null)
            interactionIcon.SetActive(false);

        SetOverlayVisibility(backFacingChair);
    }

    private void OnValidate()
    {
        ApplyMirror();
        SetOverlayVisibility(backFacingChair);
        ApplyLayering();
    }

    /// <summary>
    /// Seats either the player or an NPC at this chair's snap point.
    /// Interaction or NPC behaviour can call this method when it is ready to sit.
    /// </summary>
    public bool TrySeat(Transform character)
    {
        if (character == null || seatAnchor == null || IsOccupied)
            return false;

        occupantBody = character.GetComponentInParent<Rigidbody2D>();
        occupant = occupantBody != null ? occupantBody.transform : character;
        occupantSeatPoint = FindCharacterSeatPoint(occupant);
        occupantNPCMover = occupant.GetComponent<NPCMover>();
        occupantPlayerMovement = occupant.GetComponent<PlayerMovement>();
        occupantAnimator = occupant.GetComponentInChildren<Animator>(true);

        if (occupantPlayerMovement != null &&
            ActivePlayerSeat != null &&
            ActivePlayerSeat != this)
        {
            ClearOccupantReferences();
            return false;
        }

        occupantSittingFacing = SittingFacing;
        occupantNPCMover?.Stop();
        if (occupantNPCMover != null)
        {
            occupantNPCMover.SetRestingFacing(occupantSittingFacing);
            occupantNPCMover.SetSitting(true);
            npcMoverWasEnabled = occupantNPCMover.enabled;
            occupantNPCMover.enabled = false;
        }

        if (occupantPlayerMovement != null)
        {
            ActivePlayerSeat = this;
            playerMovementWasEnabled = occupantPlayerMovement.enabled;
            occupantPlayerMovement.enabled = false;
        }

        if (occupantBody != null)
        {
            previousBodyConstraints = occupantBody.constraints;
            occupantBody.linearVelocity = Vector2.zero;
            occupantBody.angularVelocity = 0f;
            occupantBody.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        SetAnimatorSitting(true);
        ApplyAnimatorFacing();
        CacheOccupantSorting();
        SnapOccupant();
        SetOverlayVisibility(true);
        SuspendOccupantSorting();
        ApplyLayering();
        interactionOutline?.SetHighlighted(false);
        return true;
    }

    /// <summary>
    /// Releases the current occupant and snaps it to the chair's exit point.
    /// </summary>
    public bool Stand()
    {
        if (!IsOccupied)
            return false;

        Transform releasedOccupant = occupant;
        RestoreOccupantState();

        if (exitAnchor != null)
            releasedOccupant.position = exitAnchor.position;

        return true;
    }

    /// <summary>
    /// Frees this chair without moving the occupant. Used when an NPC chapter
    /// variant is disabled and replaced by another variant.
    /// </summary>
    public bool Release(Transform character)
    {
        if (!IsOccupied || character == null)
            return false;

        Rigidbody2D characterBody = character.GetComponentInParent<Rigidbody2D>();
        Transform characterRoot = characterBody != null ? characterBody.transform : character;
        if (characterRoot != occupant)
            return false;

        RestoreOccupantState();
        return true;
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying)
        {
            ApplyLayering();
            return;
        }

        if (IsOccupied)
        {
            NPCFacingDirection facing = SittingFacing;
            if (occupantSittingFacing != facing)
            {
                occupantSittingFacing = facing;
                occupantNPCMover?.SetRestingFacing(facing);
                ApplyAnimatorFacing();
            }

            SnapOccupant();
        }

        ApplyLayering();
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;

        if (IsOccupied)
            RestoreOccupantState();
    }

    private void SnapOccupant()
    {
        Vector3 targetRootPosition = seatAnchor.position;
        if (occupantSeatPoint != null)
        {
            Vector3 seatPointOffset = GetCharacterSeatPointPosition(occupant, occupantSeatPoint) - occupant.position;
            targetRootPosition -= seatPointOffset;
        }

        occupant.position = targetRootPosition;

        if (occupantBody == null)
            return;

        occupantBody.position = targetRootPosition;
        occupantBody.linearVelocity = Vector2.zero;
        occupantBody.angularVelocity = 0f;
    }

    public Vector3 GetCharacterSeatPointPosition(Transform characterRoot, Transform seatPoint)
    {
        bool seatedFacingEast = SittingFacing is NPCFacingDirection.SouthEast or NPCFacingDirection.NorthEast;
        bool authoredFacingEast = characterRoot.TryGetComponent(out NPCSeatAssignment assignment) &&
            assignment.IsSeatPointAuthoredFacingEast(seatPoint.name == NorthCharacterSeatPointName);
        if (seatedFacingEast == authoredFacingEast)
            return seatPoint.position;

        Vector3 localSeatPoint = characterRoot.InverseTransformPoint(seatPoint.position);
        localSeatPoint.x = -localSeatPoint.x;
        return characterRoot.TransformPoint(localSeatPoint);
    }

    public Transform FindCharacterSeatPoint(Transform characterRoot)
    {
        Transform defaultSeatPoint = null;
        foreach (Transform child in characterRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child == characterRoot)
                continue;

            if (backFacingChair && child.name == NorthCharacterSeatPointName)
                return child;

            if (defaultSeatPoint == null && child.name == CharacterSeatPointName)
                defaultSeatPoint = child;
        }

        return defaultSeatPoint;
    }

    private void CacheOccupantSorting()
    {
        occupantRendererStates.Clear();
        occupantMaximumRelativeOrder = 0;

        IsometricSort occupantSorter = occupant.GetComponent<IsometricSort>();
        SpriteRenderer primaryRenderer = occupantSorter != null
            ? occupantSorter.SortRenderer
            : occupant.GetComponentInChildren<SpriteRenderer>(true);

        if (primaryRenderer == null)
            return;

        int bodySortingLayerID = primaryRenderer.sortingLayerID;
        SpriteRenderer[] renderers = occupant.GetComponentsInChildren<SpriteRenderer>(true);

        int minimumOrder = primaryRenderer.sortingOrder;
        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer.sortingLayerID == bodySortingLayerID)
                minimumOrder = Mathf.Min(minimumOrder, renderer.sortingOrder);
        }

        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer.sortingLayerID != bodySortingLayerID)
                continue;

            int relativeOrder = renderer.sortingOrder - minimumOrder;
            occupantRendererStates.Add(new RendererState(
                renderer,
                renderer.sortingLayerID,
                renderer.sortingOrder,
                relativeOrder));
            occupantMaximumRelativeOrder = Mathf.Max(
                occupantMaximumRelativeOrder,
                relativeOrder);
        }
    }

    private void SuspendOccupantSorting()
    {
        occupantSortingStates.Clear();

        foreach (MonoBehaviour behaviour in occupant.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour is not IIsometricSortable)
                continue;

            occupantSortingStates.Add(new BehaviourState(behaviour, behaviour.enabled));
            behaviour.enabled = false;
        }
    }

    private void ApplyLayering()
    {
        if (originalChair == null)
            return;

        int sortingLayerID = originalChair.sortingLayerID;
        int baseOrder = originalChair.sortingOrder;

        foreach (RendererState state in occupantRendererStates)
        {
            if (state.Renderer == null)
                continue;

            state.Renderer.sortingLayerID = sortingLayerID;
            state.Renderer.sortingOrder = baseOrder + characterOrderOffset + state.RelativeOrder;
        }

        // A seated character can contain several renderers whose relative orders
        // extend beyond characterOrderOffset. Put both cut chair panels above the
        // actual highest occupant renderer instead of relying on fixed offsets.
        GetEffectiveOverlayOffsets(out int effectiveBackOffset, out int effectiveSideOffset);
        ApplyOverlayOrder(backOverlay, sortingLayerID, baseOrder + effectiveBackOffset);
        ApplyOverlayOrder(sideOverlay, sortingLayerID, baseOrder + effectiveSideOffset);
    }

    private int GetOccupantTopOffset()
    {
        return IsOccupied && occupantRendererStates.Count > 0
            ? characterOrderOffset + occupantMaximumRelativeOrder
            : 0;
    }

    private void GetEffectiveOverlayOffsets(out int effectiveBackOffset, out int effectiveSideOffset)
    {
        int firstOrderAboveOccupant = GetOccupantTopOffset() + 1;
        effectiveBackOffset = Mathf.Max(backOverlayOrderOffset, firstOrderAboveOccupant);

        int firstOrderAboveBackOverlay = backOverlay != null && backOverlay.enabled
            ? effectiveBackOffset + 1
            : firstOrderAboveOccupant;
        effectiveSideOffset = Mathf.Max(sideOverlayOrderOffset, firstOrderAboveBackOverlay);
    }

    private static void ApplyOverlayOrder(SpriteRenderer overlay, int sortingLayerID, int sortingOrder)
    {
        if (overlay == null)
            return;

        overlay.sortingLayerID = sortingLayerID;
        overlay.sortingOrder = sortingOrder;
    }

    private void SetOverlayVisibility(bool visible)
    {
        if (backOverlay != null)
            backOverlay.enabled = visible;
        if (sideOverlay != null)
            sideOverlay.enabled = visible;
    }

    private void RestoreOccupantState()
    {
        SetAnimatorSitting(false);

        if (occupantNPCMover != null)
        {
            occupantNPCMover.enabled = npcMoverWasEnabled;
            occupantNPCMover.SetSitting(false);
        }

        if (occupantPlayerMovement != null)
            occupantPlayerMovement.enabled = playerMovementWasEnabled;

        if (occupantBody != null)
        {
            occupantBody.constraints = previousBodyConstraints;
            occupantBody.linearVelocity = Vector2.zero;
            occupantBody.angularVelocity = 0f;
        }

        foreach (RendererState state in occupantRendererStates)
        {
            if (state.Renderer == null)
                continue;

            state.Renderer.sortingLayerID = state.SortingLayerID;
            state.Renderer.sortingOrder = state.SortingOrder;
        }

        SetOverlayVisibility(backFacingChair);
        occupantRendererStates.Clear();
        occupantMaximumRelativeOrder = 0;

        foreach (BehaviourState state in occupantSortingStates)
        {
            if (state.Behaviour != null)
                state.Behaviour.enabled = state.WasEnabled;
        }
        occupantSortingStates.Clear();

        if (ActivePlayerSeat == this)
            ActivePlayerSeat = null;

        ClearOccupantReferences();
    }

    private void ClearOccupantReferences()
    {
        occupant = null;
        occupantSeatPoint = null;
        occupantBody = null;
        occupantNPCMover = null;
        occupantPlayerMovement = null;
        occupantAnimator = null;
    }

    public void interact()
    {
        if (!allowPlayerInteraction)
            return;

        Transform player = InteractionDetector.CurrentInteractor;
        if (player == null)
            return;

        if (!IsOccupied)
        {
            TrySeat(player);
            return;
        }

        Rigidbody2D playerBody = player.GetComponentInParent<Rigidbody2D>();
        Transform playerRoot = playerBody != null ? playerBody.transform : player;
        if (occupant == playerRoot)
            Stand();
    }

    public void showIcon(bool visible)
    {
        if (interactionIcon != null)
            interactionIcon.SetActive(visible && canInteract());
    }

    public void showHighlight(bool visible)
    {
        interactionOutline?.SetHighlighted(visible && canInteract() && !IsOccupied);
    }

    public void setInteracted()
    {
    }

    public bool canInteract()
    {
        return allowPlayerInteraction && (!IsOccupied || occupantPlayerMovement != null);
    }

    internal bool TryGetPlayerInteractionDistance(Collider2D playerCollider, out float sqrDistance)
    {
        sqrDistance = 0f;
        if (playerCollider == null || interactionFootprint == null)
            return false;

        ColliderDistance2D separation = interactionFootprint.Distance(playerCollider);
        if (!separation.isValid || separation.distance > playerInteractionReach)
            return false;

        float distance = Mathf.Max(0f, separation.distance);
        sqrDistance = distance * distance;
        return true;
    }

    public int incrementCounter()
    {
        return 0;
    }

    private void SetAnimatorSitting(bool sitting)
    {
        if (occupantAnimator == null)
            return;

        if (HasAnimatorParameter(occupantAnimator, IsWalkingHash, AnimatorControllerParameterType.Bool))
            occupantAnimator.SetBool(IsWalkingHash, false);

        if (HasAnimatorParameter(occupantAnimator, IsSittingHash, AnimatorControllerParameterType.Bool))
            occupantAnimator.SetBool(IsSittingHash, sitting);
    }

    private void ApplyAnimatorFacing()
    {
        if (occupantAnimator == null)
            return;

        Vector2 facing = GetFacingVector(occupantSittingFacing);
        if (HasAnimatorParameter(occupantAnimator, LastInputXHash, AnimatorControllerParameterType.Float))
            occupantAnimator.SetFloat(LastInputXHash, facing.x);
        if (HasAnimatorParameter(occupantAnimator, LastInputYHash, AnimatorControllerParameterType.Float))
            occupantAnimator.SetFloat(LastInputYHash, facing.y);
    }

    private static bool HasAnimatorParameter(
        Animator animator,
        int parameterHash,
        AnimatorControllerParameterType parameterType)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == parameterHash && parameter.type == parameterType)
                return true;
        }

        return false;
    }

    private static Vector2 GetFacingVector(NPCFacingDirection facing)
    {
        return facing switch
        {
            NPCFacingDirection.North => Vector2.up,
            NPCFacingDirection.NorthEast => new Vector2(1f, 1f),
            NPCFacingDirection.East => Vector2.right,
            NPCFacingDirection.SouthEast => new Vector2(1f, -1f),
            NPCFacingDirection.South => Vector2.down,
            NPCFacingDirection.SouthWest => new Vector2(-1f, -1f),
            NPCFacingDirection.West => Vector2.left,
            NPCFacingDirection.NorthWest => new Vector2(-1f, 1f),
            _ => Vector2.down
        };
    }

    private void ApplyMirror()
    {
        if (mirrorRoot == null)
            return;

        Vector3 scale = mirrorRoot.localScale;
        float scaleMagnitude = Mathf.Max(Mathf.Abs(scale.x), 0.0001f);
        scale.x = mirrorChair ? -scaleMagnitude : scaleMagnitude;
        mirrorRoot.localScale = scale;
    }

    private NPCFacingDirection GetEffectiveSittingFacing()
    {
        NPCFacingDirection defaultFacing = backFacingChair
            ? NPCFacingDirection.NorthWest
            : NPCFacingDirection.SouthWest;

        if (!mirrorChair)
            return defaultFacing;

        return defaultFacing switch
        {
            NPCFacingDirection.NorthEast => NPCFacingDirection.NorthWest,
            NPCFacingDirection.East => NPCFacingDirection.West,
            NPCFacingDirection.SouthEast => NPCFacingDirection.SouthWest,
            NPCFacingDirection.SouthWest => NPCFacingDirection.SouthEast,
            NPCFacingDirection.West => NPCFacingDirection.East,
            NPCFacingDirection.NorthWest => NPCFacingDirection.NorthEast,
            _ => defaultFacing
        };
    }

    private readonly struct RendererState
    {
        public RendererState(
            SpriteRenderer renderer,
            int sortingLayerID,
            int sortingOrder,
            int relativeOrder)
        {
            Renderer = renderer;
            SortingLayerID = sortingLayerID;
            SortingOrder = sortingOrder;
            RelativeOrder = relativeOrder;
        }

        public SpriteRenderer Renderer { get; }
        public int SortingLayerID { get; }
        public int SortingOrder { get; }
        public int RelativeOrder { get; }
    }

    private readonly struct BehaviourState
    {
        public BehaviourState(MonoBehaviour behaviour, bool wasEnabled)
        {
            Behaviour = behaviour;
            WasEnabled = wasEnabled;
        }

        public MonoBehaviour Behaviour { get; }
        public bool WasEnabled { get; }
    }
}
