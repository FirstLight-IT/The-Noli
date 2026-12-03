using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private const float CardinalDominanceThreshold = 0.65f;
    // Both playable walk cycles plant their feet on frames 4 and 9 of a 0.55-second loop.
    private const float FirstFootPlant = 0.20f / 0.55f;
    private const float SecondFootPlant = 0.45f / 0.55f;
    private static readonly int WalkingState = Animator.StringToHash("Base Layer.walking");
    private static readonly Vector2[] EightWayDirections =
    {
        Vector2.right,
        new Vector2(1f, 1f).normalized,
        Vector2.up,
        new Vector2(-1f, 1f).normalized,
        Vector2.left,
        new Vector2(-1f, -1f).normalized,
        Vector2.down,
        new Vector2(1f, -1f).normalized
    };

    [Header("Movement")]
    [SerializeField, Min(0f)] private float movementSpeed = 3f;
    [SerializeField, Range(1f, 89f)] private float diagonalAngle = IsometricGeometry.GroundAngle;
    [SerializeField, Range(0f, 0.95f)] private float mobileDeadzone = 0.2f;
    [SerializeField, Range(0f, 0.95f)] private float mobileReleaseDeadzone = 0.14f;
    [SerializeField, Range(0f, 20f)] private float mobileDirectionHysteresis = 7.5f;

    [Header("Audio")]
    [SerializeField] private AudioSource footsteps;
    [SerializeField] private AudioClip[] footstepClips;

    private float lastWalkTime;
    private int nextFootstep;

#if UNITY_STANDALONE_WIN
    private const float MinimumShortStepDistance = 0.08f;
    private bool trackingZaguanWalk;
    private bool playedZaguanFootstep;
    private Vector2 zaguanWalkStart;
#endif

    private Rigidbody2D rb;
    private Vector2 inputMovement;
    private Vector2 movementDirection;
    private Vector2 filteredInput;
    private Animator animator;
    private StairsTrigger activeSlope;
    private Transform dialogueFacingTarget;
    private bool discreteInputEngaged;
    private int discreteDirectionIndex = -1;
    

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        movementDirection = activeSlope != null
            ? activeSlope.GetSlopeMovement(inputMovement, diagonalAngle)
            : ToIsometricDirection(inputMovement);

        Vector2 animationInput = IsMovementBlocked() ? Vector2.zero : movementDirection;

        if(animationInput != Vector2.zero)
        {
            animator.SetBool("isWalking", true);
            animator.SetFloat("inputX", animationInput.x);
            animator.SetFloat("inputY", animationInput.y);

            filteredInput = Vector2.MoveTowards(filteredInput, animationInput, Time.deltaTime * 12f);

            float snapX = filteredInput.x > 0.3f ? 1 : (filteredInput.x < -0.3f ? -1 : 0);
            float snapY = filteredInput.y > 0.3f ? 1 : (filteredInput.y < -0.3f ? -1 : 0);

            animator.SetFloat("lastInputX", snapX);
            animator.SetFloat("lastInputY", snapY);

        }
        else
        {
            animator.SetBool("isWalking", false);
            filteredInput = Vector2.zero;

            if (dialogueFacingTarget != null)
                ApplyDialogueFacing();
        }

    }

    void FixedUpdate()
    {
        rb.linearVelocity = IsMovementBlocked()
            ? Vector2.zero
            : movementDirection * movementSpeed;
    }

    private void LateUpdate()
    {
        if (footsteps == null || footstepClips == null || footstepClips.Length == 0)
            return;

        bool movementBlocked = IsMovementBlocked() || MinigameTransitionController.IsTransitionActive;
#if UNITY_STANDALONE_WIN
        FinishShortZaguanStep(movementBlocked);
#endif

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != WalkingState)
        {
            lastWalkTime = 0f;
            return;
        }

        float walkTime = state.normalizedTime;
        float previousTime = walkTime < lastWalkTime ? 0f : lastWalkTime;
        lastWalkTime = walkTime;

        if (movementBlocked || Vector2.Dot(rb.linearVelocity, movementDirection) <= 0.1f)
        {
            return;
        }

        if (CrossedFootPlant(previousTime, walkTime, FirstFootPlant) ||
            CrossedFootPlant(previousTime, walkTime, SecondFootPlant))
            PlayFootstep();
    }

#if UNITY_STANDALONE_WIN
    private void FinishShortZaguanStep(bool movementBlocked)
    {
        bool moving = movementDirection != Vector2.zero;
        if (!moving && !trackingZaguanWalk)
            return;

        if (movementBlocked || !RoomArea.HasPlayerInside("zaguan"))
        {
            trackingZaguanWalk = false;
            return;
        }

        if (moving)
        {
            if (!trackingZaguanWalk)
            {
                trackingZaguanWalk = true;
                playedZaguanFootstep = false;
                zaguanWalkStart = rb.position;
            }

            return;
        }

        trackingZaguanWalk = false;
        // A tap can end before the first animated foot plant. Play the landing
        // as the character settles into idle, provided the body actually moved.
        if (!playedZaguanFootstep &&
            (rb.position - zaguanWalkStart).sqrMagnitude >= MinimumShortStepDistance * MinimumShortStepDistance)
        {
            PlayFootstep();
        }
    }
#endif

    private void PlayFootstep()
    {
        AudioClip clip = footstepClips[nextFootstep];
        nextFootstep = (nextFootstep + 1) % footstepClips.Length;
        if (clip == null)
            return;

#if UNITY_STANDALONE_WIN
        float volumeScale = RoomArea.HasPlayerInside("zaguan") ? 2f : 1f;
        footsteps.PlayOneShot(clip, volumeScale);
        playedZaguanFootstep = true;
#else
        footsteps.PlayOneShot(clip);
#endif
    }

    private static bool CrossedFootPlant(float previousTime, float walkTime, float footPlant)
    {
        return Mathf.FloorToInt(walkTime - footPlant) > Mathf.FloorToInt(previousTime - footPlant);
    }

    private void OnDisable()
    {
        lastWalkTime = 0f;
#if UNITY_STANDALONE_WIN
        trackingZaguanWalk = false;
#endif
        if (footsteps != null)
            footsteps.Stop();
    }

    private static bool IsMovementBlocked()
    {
        return InventoryController.IsJournalOpen ||
               PauseMenuController.IsPaused ||
               ChapterController.IsChapterOpening ||
               ScreenFade.IsTransitioning ||
               AmbientNPC.IsHintCameraPanning ||
               (NarrationController.Instance != null && NarrationController.Instance.IsNarrationActive) ||
               (DialogueController.Instance != null && DialogueController.Instance.IsDialogueActive) ||
               (ArtifactDialogueController.Instance != null && ArtifactDialogueController.Instance.IsDialogueActive);
    }

    public void playerMovement(InputAction.CallbackContext context)
    {
        Vector2 input = context.ReadValue<Vector2>();
        if (!ShouldUseDiscreteInput())
        {
            discreteInputEngaged = false;
            discreteDirectionIndex = -1;
            inputMovement = input;
            return;
        }

        float activeDeadzone = discreteInputEngaged
            ? Mathf.Min(mobileReleaseDeadzone, mobileDeadzone)
            : mobileDeadzone;
        inputMovement = QuantizeDiscreteInput(input, activeDeadzone);
        discreteInputEngaged = inputMovement != Vector2.zero;
    }

    private static bool ShouldUseDiscreteInput()
    {
#if UNITY_EDITOR
        // Allows the on-screen controls to be tested with a mouse in Play Mode.
        return true;
#else
        return Application.isMobilePlatform;
#endif
    }

    internal static Vector2 QuantizeToEightWay(Vector2 input, float deadzone)
    {
        if (input.magnitude <= deadzone)
        {
            return Vector2.zero;
        }

        const float DirectionStep = 45f;
        float inputAngle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg;
        int directionIndex = Mathf.RoundToInt(inputAngle / DirectionStep);
        directionIndex = (directionIndex % EightWayDirections.Length +
                          EightWayDirections.Length) % EightWayDirections.Length;

        // Stick distance controls only engage/release. Every active direction is
        // a unit vector, so movement always uses one of eight angles at full speed.
        return EightWayDirections[directionIndex];
    }

    private Vector2 QuantizeDiscreteInput(Vector2 input, float deadzone)
    {
        if (input.magnitude <= deadzone)
        {
            discreteDirectionIndex = -1;
            return Vector2.zero;
        }

        const float DirectionStep = 45f;
        const float HalfDirectionStep = DirectionStep * 0.5f;
        float inputAngle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg;

        // Hold the current direction slightly beyond its normal 22.5-degree
        // boundary. This prevents small thumb/mouse movements from rapidly
        // flipping between two adjacent directions.
        if (discreteDirectionIndex >= 0)
        {
            float currentDirectionAngle = discreteDirectionIndex * DirectionStep;
            float angleFromCurrent = Mathf.Abs(
                Mathf.DeltaAngle(currentDirectionAngle, inputAngle));

            if (angleFromCurrent <= HalfDirectionStep + mobileDirectionHysteresis)
                return EightWayDirections[discreteDirectionIndex];
        }

        discreteDirectionIndex = WrapDirectionIndex(
            Mathf.RoundToInt(inputAngle / DirectionStep));
        return EightWayDirections[discreteDirectionIndex];
    }

    private static int WrapDirectionIndex(int directionIndex)
    {
        return (directionIndex % EightWayDirections.Length +
                EightWayDirections.Length) % EightWayDirections.Length;
    }

    private Vector2 ToIsometricDirection(Vector2 input)
    {
        float inputMagnitude = Mathf.Clamp01(input.magnitude);
        if (inputMagnitude <= Mathf.Epsilon)
            return Vector2.zero;

        float angleInRadians = diagonalAngle * Mathf.Deg2Rad;
        Vector2 angledInput = new(
            input.x * Mathf.Cos(angleInRadians),
            input.y * Mathf.Sin(angleInRadians));

        return angledInput.normalized * inputMagnitude;
    }

    public void EnterSlope(StairsTrigger slope)
    {
        activeSlope = slope;
    }

    public void ExitSlope(StairsTrigger slope)
    {
        if (activeSlope == slope)
        {
            activeSlope = null;
        }
    }

    public void BeginDialogueFacing(Transform speaker)
    {
        if (speaker == null || speaker == transform)
            return;

        dialogueFacingTarget = speaker;
        ApplyDialogueFacing();
    }

    public void EndDialogueFacing()
    {
        dialogueFacingTarget = null;
    }

    private void ApplyDialogueFacing()
    {
        if (animator == null || dialogueFacingTarget == null)
            return;

        // Character roots and camera pivots can sit at different vertical offsets.
        // Measure from the rendered character so close speakers do not get
        // misclassified as being above or below the player.
        Vector2 playerPosition = animator != null
            ? animator.transform.position
            : transform.position;
        Vector2 worldDirection = (Vector2)dialogueFacingTarget.position - playerPosition;
        if (worldDirection.sqrMagnitude <= 0.0001f)
            return;

        float angleInRadians = diagonalAngle * Mathf.Deg2Rad;
        Vector2 isometricDirection = new(
            worldDirection.x / Mathf.Max(0.01f, Mathf.Cos(angleInRadians)),
            worldDirection.y / Mathf.Max(0.01f, Mathf.Sin(angleInRadians)));
        Vector2 facing = SnapFacing(isometricDirection);

        animator.SetBool("isWalking", false);
        animator.SetFloat("inputX", facing.x);
        animator.SetFloat("inputY", facing.y);
        animator.SetFloat("lastInputX", facing.x);
        animator.SetFloat("lastInputY", facing.y);
    }

    private static Vector2 SnapFacing(Vector2 direction)
    {
        float absX = Mathf.Abs(direction.x);
        float absY = Mathf.Abs(direction.y);

        if (absX <= absY * CardinalDominanceThreshold)
            return direction.y >= 0f ? Vector2.up : Vector2.down;

        if (absY <= absX * CardinalDominanceThreshold)
            return direction.x >= 0f ? Vector2.right : Vector2.left;

        return new Vector2(Mathf.Sign(direction.x), Mathf.Sign(direction.y));
    }

}
