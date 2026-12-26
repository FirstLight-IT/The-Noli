using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(NPCMover))]
public class NPCFixedRoute : MonoBehaviour
{
    [Serializable]
    private class RouteDefinition
    {
        [SerializeField] private string routeId;
        [SerializeField] private Transform[] routePoints = new Transform[0];
        [Tooltip("After this route finishes, replace the NPC's resting direction with Arrival Facing.")]
        [SerializeField] private bool overrideArrivalFacing;
        [SerializeField] private NPCFacingDirection arrivalFacing = NPCFacingDirection.South;

        [Tooltip("Resume an in-progress route when loading an existing save.")]
        [SerializeField] private bool restoreSavedProgress = true;

        public string RouteId => routeId;
        public bool RestoreSavedProgress => restoreSavedProgress;
        public Transform[] RoutePoints => routePoints;
        public bool OverrideArrivalFacing => overrideArrivalFacing;
        public NPCFacingDirection ArrivalFacing => arrivalFacing;
    }

    public event Action RouteCompleted;

    [Header("Test Controls")]
    [SerializeField] private bool followRouteOnStart;
    [SerializeField] private string routeToFollowOnStart;
    [Tooltip("Resume a sibling NPC Patrol after this scripted route finishes.")]
    [SerializeField] private bool resumePatrolAfterRoute = true;

    [Header("Routes")]
    [SerializeField] private RouteDefinition[] routes = new RouteDefinition[0];
    [SerializeField, Min(0f)] private float waitAtPoint;
    [SerializeField, Min(0f)] private float teleportArrivalTolerance = 0.25f;

    private NPCMover mover;
    private NPCPatrol patrol;
    private NPC interactionNpc;
    private Transform[] activeRoutePoints;
    private Coroutine waitRoutine;
    private int currentPointIndex;
    private bool isFollowingRoute;
    private RouteDefinition activeRoute;
    private bool shouldResumePatrol;
    private bool isRoomTransition;
    private bool hasInteractionLock;
    private bool interactionWasEnabled;

    public bool IsFollowingRoute => isFollowingRoute;

    private void Awake()
    {
        mover = GetComponent<NPCMover>();
        TryGetComponent(out patrol);
        TryGetComponent(out interactionNpc);
    }

    private void OnEnable()
    {
        mover.Arrived += HandleArrived;
        mover.Teleported += HandleTeleported;
    }

    private void Start()
    {
        if (followRouteOnStart && !isFollowingRoute)
            BeginRoute();
    }

    private void OnDisable()
    {
        mover.Arrived -= HandleArrived;
        mover.Teleported -= HandleTeleported;

        if (waitRoutine != null)
            StopCoroutine(waitRoutine);

        waitRoutine = null;
        isFollowingRoute = false;
        activeRoute = null;
        shouldResumePatrol = false;
        RestoreInteractionAfterRoute();
    }

    public void BeginRoute()
    {
        if (!string.IsNullOrWhiteSpace(routeToFollowOnStart))
        {
            TryBeginRoute(routeToFollowOnStart);
            return;
        }

        // Keep Route On Start convenient for NPCs with a single route. An ID is
        // only necessary when this component has multiple routes to choose from.
        if (routes != null && routes.Length == 1 && routes[0] != null)
        {
            TryBeginRoute(routes[0].RoutePoints, true, routes[0]);
            return;
        }

        Debug.LogWarning(
            $"{gameObject.name} needs a Route To Follow On Start because it does not have exactly one configured route.",
            this);
    }

    public bool HasConfiguredRoute(string routeId)
    {
        return TryGetRoute(routeId, out RouteDefinition route) &&
               route.RoutePoints != null &&
               route.RoutePoints.Length > 0;
    }

    public bool IsFollowingNamedRoute(string routeId)
    {
        return isFollowingRoute && activeRoute != null &&
               string.Equals(activeRoute.RouteId, routeId, StringComparison.Ordinal);
    }

    public NPCFixedRouteSaveData CaptureProgress()
    {
        if (!isFollowingRoute || activeRoute == null ||
            string.IsNullOrWhiteSpace(activeRoute.RouteId) ||
            interactionNpc == null || string.IsNullOrWhiteSpace(interactionNpc.NpcID))
        {
            return null;
        }

        NPCFixedRouteSaveData progress = new()
        {
            npcId = interactionNpc.NpcID,
            routeId = activeRoute.RouteId,
            nextPointIndex = currentPointIndex,
            interactionLocked = hasInteractionLock
        };

        progress.position.Set(GetComponent<Rigidbody2D>().position);
        return progress;
    }

    public bool TryRestoreProgress(NPCFixedRouteSaveData progress)
    {
        if (progress?.position == null || !TryGetRoute(progress.routeId, out RouteDefinition route))
            return false;

        if (!route.RestoreSavedProgress)
            return true;

        if (route.RoutePoints == null ||
            progress.nextPointIndex < 0 ||
            progress.nextPointIndex >= route.RoutePoints.Length ||
            route.RoutePoints[progress.nextPointIndex] == null)
        {
            return false;
        }

        mover.Stop();
        SetPosition(progress.position.ToVector2());

        if (!TryBeginRoute(route.RoutePoints, true, route, progress.nextPointIndex))
            return false;

        if (progress.interactionLocked)
            TryDisableInteractionUntilRouteCompletes();

        return true;
    }

    public bool TryApplyCompletedRoute(string routeId)
    {
        if (!TryGetRoute(routeId, out RouteDefinition route) ||
            !TryGetRouteDestination(route, out Transform destination))
        {
            Debug.LogWarning(
                $"{gameObject.name} has no valid destination for fixed NPC route '{routeId}'.",
                this);
            return false;
        }

        CancelRoute();

        // A route ending at a door finishes on the other side of that door.
        if (destination.TryGetComponent(out NPCDoorRoutePoint doorPoint) &&
            doorPoint.Door != null && doorPoint.Door.NPCLandingPoint != null)
        {
            destination = doorPoint.Door.NPCLandingPoint;
        }

        SetPosition(destination.position);
        ApplyArrivalFacing(route);
        return true;
    }

    private void SetPosition(Vector2 position)
    {
        GetComponent<Rigidbody2D>().position = position;
        Physics2D.SyncTransforms();
    }

    public bool TryBeginRoute(string routeId, int firstPointIndex = 0)
    {
        if (!TryGetRoute(routeId, out RouteDefinition route))
        {
            Debug.LogWarning($"{gameObject.name} has no fixed NPC route with ID '{routeId}'.", this);
            return false;
        }

        if (firstPointIndex < 0 || route.RoutePoints == null || firstPointIndex >= route.RoutePoints.Length)
            return false;

        return TryBeginRoute(route.RoutePoints, true, route, firstPointIndex);
    }

    public bool TryDisableInteractionUntilRouteCompletes()
    {
        if (!isFollowingRoute)
            return false;

        if (hasInteractionLock)
            return true;

        if (interactionNpc == null && !TryGetComponent(out interactionNpc))
            return false;

        interactionWasEnabled = interactionNpc.IsInteractionEnabled;
        hasInteractionLock = true;
        interactionNpc.SetInteractionEnabled(false);
        return true;
    }

    public bool TryBeginRoute(Transform[] requestedRoutePoints, bool allowPatrolResume)
    {
        return TryBeginRoute(requestedRoutePoints, allowPatrolResume, null);
    }

    public bool TryGetRoutePoints(string routeId, out Transform[] points)
    {
        points = TryGetRoute(routeId, out RouteDefinition route) ? route.RoutePoints : null;
        return points != null && points.Length > 0;
    }

    public bool TryBeginRoomTransition(Transform[] routePoints)
    {
        return TryBeginRoute(routePoints, false, null, roomTransition: true);
    }

    private bool TryBeginRoute(
        Transform[] requestedRoutePoints,
        bool allowPatrolResume,
        RouteDefinition route,
        int pointIndex = 0,
        bool roomTransition = false)
    {
        if (requestedRoutePoints == null || requestedRoutePoints.Length == 0)
        {
            Debug.LogWarning($"{gameObject.name} has no fixed NPC route points.", this);
            return false;
        }

        shouldResumePatrol = allowPatrolResume &&
                             resumePatrolAfterRoute &&
                             patrol != null &&
                             (patrol.IsPatrolling || patrol.IsSuspended || patrol.PatrolOnStart);

        if (patrol != null && patrol.IsPatrolling)
            patrol.SuspendPatrol();

        if (waitRoutine != null)
        {
            StopCoroutine(waitRoutine);
            waitRoutine = null;
        }

        currentPointIndex = pointIndex;
        activeRoute = route;
        activeRoutePoints = requestedRoutePoints;
        isRoomTransition = roomTransition;
        isFollowingRoute = true;
        MoveToCurrentPoint();
        return true;
    }

    private bool TryGetRoute(string routeId, out RouteDefinition matchingRoute)
    {
        matchingRoute = null;

        if (string.IsNullOrWhiteSpace(routeId) || routes == null)
            return false;

        foreach (RouteDefinition route in routes)
        {
            if (route == null || !string.Equals(route.RouteId, routeId, StringComparison.Ordinal))
                continue;

            if (matchingRoute != null)
            {
                Debug.LogError($"{gameObject.name} contains duplicate fixed route ID '{routeId}'.", this);
                matchingRoute = null;
                return false;
            }

            matchingRoute = route;
        }

        return matchingRoute != null;
    }

    private static bool TryGetRouteDestination(RouteDefinition route, out Transform destination)
    {
        destination = null;

        if (route == null || route.RoutePoints == null)
            return false;

        for (int index = route.RoutePoints.Length - 1; index >= 0; index--)
        {
            if (route.RoutePoints[index] == null)
                continue;

            destination = route.RoutePoints[index];
            return true;
        }

        return false;
    }

    public void CancelRoute()
    {
        if (waitRoutine != null)
            StopCoroutine(waitRoutine);

        waitRoutine = null;
        isFollowingRoute = false;
        shouldResumePatrol = false;
        activeRoute = null;
        activeRoutePoints = null;
        mover.Stop();
        RestoreInteractionAfterRoute();
    }

    private void HandleArrived()
    {
        if (!isFollowingRoute)
            return;

        Transform reachedPoint = currentPointIndex < activeRoutePoints.Length
            ? activeRoutePoints[currentPointIndex]
            : null;

        if (reachedPoint != null &&
            reachedPoint.TryGetComponent(out NPCDoorRoutePoint doorPoint))
        {
            if (doorPoint.Door == null)
            {
                Debug.LogError($"{reachedPoint.name} needs a Teleport Door reference.", doorPoint);
                CancelRoute();
                return;
            }

            if (!doorPoint.Door.TeleportNPC(mover))
            {
                Debug.LogError($"{gameObject.name} could not use {doorPoint.Door.name}.", this);
                CancelRoute();
            }

            return;
        }

        currentPointIndex++;
        ContinueAfterOptionalWait();
    }

    private void HandleTeleported(Transform arrivalPoint)
    {
        if (!isFollowingRoute)
            return;

        // Entering the trigger completes the route's door-entrance point.
        currentPointIndex++;

        // The teleport itself completes an explicitly listed arrival point.
        if (currentPointIndex < activeRoutePoints.Length &&
            IsMatchingArrivalPoint(activeRoutePoints[currentPointIndex], arrivalPoint))
        {
            currentPointIndex++;
        }

        MoveToCurrentPoint();
    }

    private bool IsMatchingArrivalPoint(Transform routePoint, Transform arrivalPoint)
    {
        if (routePoint == null || arrivalPoint == null)
            return false;

        return routePoint == arrivalPoint ||
               Vector2.Distance(routePoint.position, arrivalPoint.position) <= teleportArrivalTolerance;
    }

    private void ContinueAfterOptionalWait()
    {
        if (currentPointIndex >= activeRoutePoints.Length)
        {
            CompleteRoute();
            return;
        }

        if (waitAtPoint <= 0f)
        {
            MoveToCurrentPoint();
            return;
        }

        waitRoutine = StartCoroutine(WaitThenContinue());
    }

    private IEnumerator WaitThenContinue()
    {
        yield return new WaitForSeconds(waitAtPoint);
        waitRoutine = null;
        MoveToCurrentPoint();
    }

    private void MoveToCurrentPoint()
    {
        while (currentPointIndex < activeRoutePoints.Length && activeRoutePoints[currentPointIndex] == null)
            currentPointIndex++;

        if (currentPointIndex >= activeRoutePoints.Length)
        {
            CompleteRoute();
            return;
        }

        if (isRoomTransition)
            mover.MoveAlongPatrolSegment(activeRoutePoints[currentPointIndex]);
        else
            mover.MoveTo(activeRoutePoints[currentPointIndex]);
    }

    private void CompleteRoute()
    {
        RouteDefinition completedRoute = activeRoute;
        mover.Stop();
        isFollowingRoute = false;
        activeRoute = null;
        activeRoutePoints = null;

        ApplyArrivalFacing(completedRoute);

        bool resumePatrol = shouldResumePatrol && patrol != null;
        shouldResumePatrol = false;

        if (resumePatrol)
            patrol.ResumePatrol();

        RestoreInteractionAfterRoute();

        // External mission logic runs last, so it can override the resumed patrol.
        RouteCompleted?.Invoke();
    }

    private void ApplyArrivalFacing(RouteDefinition route)
    {
        if (route != null && route.OverrideArrivalFacing)
            mover.SetRestingFacing(route.ArrivalFacing);
    }

    private void RestoreInteractionAfterRoute()
    {
        if (!hasInteractionLock)
            return;

        if (interactionNpc != null)
            interactionNpc.SetInteractionEnabled(interactionWasEnabled);

        hasInteractionLock = false;
    }
}
