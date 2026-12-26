using System;
using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class GuestArrivalMissionStep : NPCMovementMissionStep
{
    private sealed class Guest
    {
        public NPC Npc;
        public NPCFixedRoute Route;
        public NPCMover Mover;
        public string RouteId;
        public TeleportDoor LastDoor;
        public bool WasInteractive;
    }

    [Tooltip("Time the guests stand still after the arrival shot fades in.")]
    [FormerlySerializedAs("caidaHoldDuration")]
    [SerializeField, Min(0f)] private float arrivalHoldDuration = 0.5f;
    [Tooltip("Time to show the guests walking before fading back to the player.")]
    [FormerlySerializedAs("caidaWalkPreviewDuration")]
    [SerializeField, Min(0f)] private float walkPreviewDuration = 1f;
    [Tooltip("First waypoint to walk toward, starting at 0. Place guests at their starting positions in the scene.")]
    [SerializeField, Min(0)] private int firstWalkingPointIndex;
    [SerializeField] private float cameraHeightAboveFeet = 1.35f;

    private static GuestArrivalMissionStep activeArrival;
    public static bool IsArrivalPlaying => activeArrival != null && activeArrival.lockPlayerControls;

    private Guest[] guests;
    private Rigidbody2D playerBody;
    private RigidbodyConstraints2D savedPlayerConstraints;
    private CinemachineCamera virtualCamera;
    private Transform playerFollow;
    private Transform shotTarget;
    private ScreenFade fade;
    private bool lockPlayerControls;
    private bool reachedBlack;
    private bool guestCrossedDoor;

    protected override void OnStepActivated()
    {
        if (activeArrival != null)
        {
            FailStep("A guest arrival is already playing.");
            return;
        }

        activeArrival = this;
        lockPlayerControls = true;
        StartCoroutine(PlayArrival());
    }

    public override bool ApplyCompletedWorldState()
    {
        if (!TryResolveGuests(out Guest[] cast))
        {
            Debug.LogWarning("Could not restore the guests to their arrival destinations.", this);
            return false;
        }

        bool restored = true;
        foreach (Guest guest in cast)
        {
            guest.Npc.gameObject.SetActive(true);
            restored &= guest.Route.TryApplyCompletedRoute(guest.RouteId);
        }
        return restored;
    }

    // A save made during the approach resumes at the starting positions in the scene.
    protected override void RestoreProgress(MissionStepProgressSaveData savedProgress) { }

    private IEnumerator PlayArrival()
    {
        // Let checkpoint and dialogue cleanup finish before taking the camera.
        yield return null;
        while (ScreenFade.IsTransitioning || ChapterController.IsChapterOpening)
            yield return null;

        if (!TryResolveGuests(out guests))
        {
            ReleaseArrival();
            FailStep("The guest arrival needs unique NPCs and configured fixed routes with a valid first walking waypoint.");
            yield break;
        }

        bool showShot = TryTakeCamera();
        if (showShot)
        {
            yield return FadeThroughBlack(() =>
            {
                RevealGuests();
                UpdateShotTarget();
                virtualCamera.Follow = shotTarget;
                virtualCamera.PreviousStateIsValid = false;
            });
            showShot = reachedBlack;
        }

        if (showShot)
        {
            if (arrivalHoldDuration > 0f)
                yield return new WaitForSecondsRealtime(arrivalHoldDuration);
        }
        else
        {
            RevealGuests();
            ReleaseCameraAndPlayer();
        }

        foreach (Guest guest in guests)
        {
            if (guest.Route.TryBeginRoute(guest.RouteId, firstWalkingPointIndex))
                continue;

            ReleaseArrival();
            FailStep($"Could not start the arrival route for '{guest.Npc.NpcID}'.");
            yield break;
        }

        if (showShot)
        {
            float returnAt = Time.unscaledTime + walkPreviewDuration;
            while (!guestCrossedDoor && Time.unscaledTime < returnAt)
            {
                UpdateShotTarget();
                yield return null;
            }

            yield return FadeThroughBlack(RestoreCamera);
            ReleaseCameraAndPlayer();
        }

        // Guests continue along their routes after the camera returns.
        while (guests.Any(guest => guest.Route.IsFollowingRoute))
            yield return null;

        ReleaseArrival();
        FinishStep();
    }

    private bool TryTakeCamera()
    {
        fade = ScreenFade.Instance;
        Camera mainCamera = Camera.main;
        if (mainCamera != null && mainCamera.TryGetComponent(out CinemachineBrain brain))
            virtualCamera = brain.ActiveVirtualCamera as CinemachineCamera;

        PlayerCharacter player = PlayerCharacter.Instance;
        TeleportDoor arrivalDoor = guests[0].LastDoor;
        BoxCollider2D destinationRoom = arrivalDoor != null
            ? arrivalDoor.NPCLandingPoint.GetComponentInParent<BoxCollider2D>()
            : null;
        if (fade == null || !fade.isActiveAndEnabled || virtualCamera == null || virtualCamera.Follow == null ||
            player == null || !player.TryGetComponent(out Rigidbody2D body) ||
            (destinationRoom != null && !destinationRoom.OverlapPoint(body.position)))
            return false;

        DialogueController.Instance?.ReleaseSpeakerCameraFocus();
        playerFollow = virtualCamera.Follow;
        playerBody = body;
        savedPlayerConstraints = body.constraints;
        body.linearVelocity = Vector2.zero;
        body.constraints = RigidbodyConstraints2D.FreezeAll;
        shotTarget = new GameObject("Guest Arrival Camera Target").transform;
        shotTarget.SetParent(transform);
        return true;
    }

    private void RevealGuests()
    {
        foreach (Guest guest in guests)
        {
            guest.Npc.gameObject.SetActive(true);
            guest.Route.CancelRoute();
            guest.WasInteractive = guest.Npc.IsInteractionEnabled;
            guest.Npc.SetInteractionEnabled(false);
            if (shotTarget != null)
                guest.Mover.Teleported += HandleGuestTeleported;
        }
    }

    private bool TryResolveGuests(out Guest[] result)
    {
        result = null;
        ChapterController chapter = ChapterController.Instance;
        if (chapter == null || MovementTargets == null || MovementTargets.Length == 0 ||
            MovementTargets.Select(target => target.npcId).Distinct(StringComparer.OrdinalIgnoreCase).Count() !=
                MovementTargets.Length)
            return false;

        NPC[] chapterNpcs = chapter.ContentRoots
            .Where(root => root != null && root.Chapter == chapter.ActiveChapter)
            .SelectMany(root => root.GetComponentsInChildren<NPC>(includeInactive: true))
            .ToArray();

        Guest[] cast = new Guest[MovementTargets.Length];
        for (int index = 0; index < cast.Length; index++)
        {
            MovementTarget target = MovementTargets[index];
            NPC npc = Array.Find(chapterNpcs, candidate =>
                string.Equals(candidate.NpcID, target.npcId, StringComparison.OrdinalIgnoreCase) &&
                candidate.transform.parent != null && candidate.transform.parent.gameObject.activeInHierarchy &&
                candidate.TryGetComponent(out NPCFixedRoute candidateRoute) &&
                candidateRoute.HasConfiguredRoute(target.routeId));
            if (npc == null || !npc.TryGetComponent(out NPCFixedRoute route) || !route.enabled ||
                !npc.TryGetComponent(out NPCMover mover) || !mover.enabled ||
                !route.TryGetRoutePoints(target.routeId, out Transform[] points))
                return false;

            if (firstWalkingPointIndex < 0 || firstWalkingPointIndex >= points.Length ||
                points.Skip(firstWalkingPointIndex).Any(point => point == null))
                return false;

            TeleportDoor lastDoor = null;
            foreach (Transform point in points.Skip(firstWalkingPointIndex))
            {
                if (!point.TryGetComponent(out NPCDoorRoutePoint doorPoint))
                    continue;
                if (doorPoint.Door == null || doorPoint.Door.NPCLandingPoint == null)
                    return false;
                lastDoor = doorPoint.Door;
            }

            cast[index] = new Guest
            {
                Npc = npc,
                Route = route,
                Mover = mover,
                RouteId = target.routeId,
                LastDoor = lastDoor
            };
        }

        result = cast;
        return true;
    }

    private void HandleGuestTeleported(Transform landingPoint) => guestCrossedDoor = true;

    private IEnumerator FadeThroughBlack(Action action)
    {
        reachedBlack = false;
        if (fade != null && fade.BeginTransition(() =>
            {
                if (activeArrival == this)
                {
                    action();
                    reachedBlack = true;
                }
            }))
        {
            while (fade != null && fade.isActiveAndEnabled && ScreenFade.IsTransitioning)
                yield return null;
        }
    }

    private void UpdateShotTarget()
    {
        Bounds bounds = new(guests[0].Mover.transform.position, Vector3.zero);
        foreach (Guest guest in guests)
            bounds.Encapsulate(guest.Mover.transform.position);
        shotTarget.position = bounds.center + Vector3.up * cameraHeightAboveFeet;
    }

    private void RestoreCamera()
    {
        if (virtualCamera != null && playerFollow != null)
        {
            virtualCamera.Follow = playerFollow;
            virtualCamera.PreviousStateIsValid = false;
        }
        playerFollow = null;
    }

    private void ReleaseCameraAndPlayer()
    {
        RestoreCamera();
        if (shotTarget != null)
        {
            foreach (Guest guest in guests)
            {
                if (guest.Mover != null)
                    guest.Mover.Teleported -= HandleGuestTeleported;
            }
            Destroy(shotTarget.gameObject);
        }
        shotTarget = null;

        if (playerBody != null)
            playerBody.constraints = savedPlayerConstraints;
        playerBody = null;
        lockPlayerControls = false;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        StopAllCoroutines();
        ReleaseArrival();
    }

    private void ReleaseArrival()
    {
        ReleaseCameraAndPlayer();
        if (guests != null)
        {
            foreach (Guest guest in guests)
            {
                if (guest.Route != null && guest.Route.isActiveAndEnabled)
                    guest.Route.CancelRoute();
                if (guest.Npc != null && guest.Npc.isActiveAndEnabled)
                    guest.Npc.SetInteractionEnabled(guest.WasInteractive);
            }
        }

        guests = null;
        if (activeArrival == this)
            activeArrival = null;
    }
}
