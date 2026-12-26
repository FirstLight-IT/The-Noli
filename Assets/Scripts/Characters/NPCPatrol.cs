using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

[RequireComponent(typeof(NPCMover))]
public class NPCPatrol : MonoBehaviour
{
    private const float BlockedRerouteRetryDelay = 0.25f;

    public event Action<NPCWaypoint> WaypointReached;

    [Header("Patrol")]
    [SerializeField] private bool patrolOnStart = true;
    [SerializeField, Min(0f)] private float waitAtWaypoint = 1f;

    [Header("Waypoint Network")]
    [SerializeField] private bool useWaypointNetwork;
    [SerializeField] private NPCWaypoint startingWaypoint;

    [Header("Simple Patrol")]
    [SerializeField] private bool pingPongPatrol;
    [SerializeField] private Transform[] waypoints = new Transform[0];

    private readonly List<NPCWaypoint> waypointChoices = new();

    private NPCMover mover;
    private Coroutine waitRoutine;
    private int currentWaypointIndex;
    private int lastReachedSimpleIndex = -1;
    private int patrolDirection = 1;
    private bool isPatrolling;
    private NPCWaypoint targetNetworkWaypoint;
    private NPCWaypoint lastReachedNetworkWaypoint;
    private NPCWaypoint previousNetworkWaypoint;
    private bool isReturningToReroute;
    private NPCWaypoint blockedDestinationToAvoid;
    private NPCWaypoint navigationDestination;

    public bool IsPatrolling => isPatrolling;
    public bool IsSuspended { get; private set; }
    public bool PatrolOnStart => patrolOnStart;
    public bool UsesWaypointNetwork => useWaypointNetwork;
    // A room timer may fire between any two physics ticks. A waypoint we
    // departed from is only history until we actually arrive there again.
    public NPCWaypoint CurrentNetworkWaypoint =>
        isPatrolling && lastReachedNetworkWaypoint != null &&
        mover.IsStandingAt(lastReachedNetworkWaypoint.transform) ? lastReachedNetworkWaypoint : null;
    public NPCWaypoint NavigationDestination => navigationDestination;

    private void Awake()
    {
        mover = GetComponent<NPCMover>();
    }

    private void OnEnable()
    {
        mover.Arrived += HandleArrived;
        mover.Blocked += HandleBlocked;
    }

    private void Start()
    {
        if (patrolOnStart && !isPatrolling &&
            (!TryGetComponent(out NPCFixedRoute fixedRoute) || !fixedRoute.IsFollowingRoute))
        {
            BeginPatrol();
        }
    }

    private void OnDisable()
    {
        mover.Arrived -= HandleArrived;
        mover.Blocked -= HandleBlocked;

        if (waitRoutine != null)
            StopCoroutine(waitRoutine);

        waitRoutine = null;
        isPatrolling = false;
        IsSuspended = false;
    }

    public void BeginPatrol()
    {
        BeginPatrolAt(useWaypointNetwork ? startingWaypoint : null);
    }

    public void BeginPatrolAt(NPCWaypoint networkStartingWaypoint)
    {
        if (TryGetComponent(out NPCFixedRoute fixedRoute) && fixedRoute.IsFollowingRoute)
            fixedRoute.CancelRoute();

        if (waitRoutine != null)
        {
            StopCoroutine(waitRoutine);
            waitRoutine = null;
        }

        currentWaypointIndex = waypoints == null ? -1 : Array.FindIndex(waypoints, point => point != null);
        lastReachedSimpleIndex = -1;
        patrolDirection = 1;
        previousNetworkWaypoint = null;
        lastReachedNetworkWaypoint = null;
        isReturningToReroute = false;
        blockedDestinationToAvoid = null;
        navigationDestination = null;
        targetNetworkWaypoint = useWaypointNetwork
            ? networkStartingWaypoint != null ? networkStartingWaypoint : startingWaypoint
            : null;

        if (GetCurrentTarget() == null)
        {
            Debug.LogWarning($"{gameObject.name} has no valid NPC patrol starting point.", this);
            isPatrolling = false;
            return;
        }

        isPatrolling = true;
        IsSuspended = false;
        MoveToCurrentTarget();
    }

    public void CancelPatrol()
    {
        if (waitRoutine != null)
            StopCoroutine(waitRoutine);

        waitRoutine = null;
        isPatrolling = false;
        IsSuspended = false;
        mover.Stop();
    }

    public void SuspendPatrol()
    {
        if (!isPatrolling)
            return;

        if (waitRoutine != null)
            StopCoroutine(waitRoutine);

        waitRoutine = null;
        isPatrolling = false;
        IsSuspended = true;
        mover.Stop();
    }

    public bool TrySetNavigationDestination(NPCWaypoint destination)
    {
        if (!useWaypointNetwork || destination == null)
            return false;

        navigationDestination = destination;
        return true;
    }

    public void ClearNavigationDestination()
    {
        navigationDestination = null;
    }

    public void ResumePatrol()
    {
        if (!IsSuspended)
        {
            BeginPatrol();
            return;
        }

        IsSuspended = false;
        isPatrolling = true;
        MoveToCurrentTarget();
    }

    private void HandleArrived()
    {
        if (!isPatrolling || mover.HasDestination)
            return;

        bool returned = isReturningToReroute;
        isReturningToReroute = false;
        if (useWaypointNetwork)
        {
            if (!returned)
                previousNetworkWaypoint = lastReachedNetworkWaypoint;
            lastReachedNetworkWaypoint = targetNetworkWaypoint;
            WaypointReached?.Invoke(lastReachedNetworkWaypoint);

            if (!isPatrolling)
                return;
        }
        else
        {
            lastReachedSimpleIndex = currentWaypointIndex;
        }

        if (returned)
        {
            AdvancePatrol();
            return;
        }

        float waitDuration = GetCurrentWaypointWaitTime();
        if (waitDuration <= 0f)
        {
            AdvancePatrol();
            return;
        }

        NPCWaypoint reachedWaypoint = null;
        if (useWaypointNetwork)
        {
            reachedWaypoint = lastReachedNetworkWaypoint;
        }
        else if (waypoints != null && currentWaypointIndex >= 0 && currentWaypointIndex < waypoints.Length &&
                 waypoints[currentWaypointIndex] != null)
        {
            waypoints[currentWaypointIndex].TryGetComponent(out reachedWaypoint);
        }

        if (reachedWaypoint != null && reachedWaypoint.OverrideWaitFacing)
            mover.SetRestingFacing(reachedWaypoint.WaitFacing);

        waitRoutine = StartCoroutine(WaitThenAdvance(waitDuration));
    }

    private IEnumerator WaitThenAdvance(float waitDuration)
    {
        yield return new WaitForSeconds(waitDuration);
        waitRoutine = null;
        AdvancePatrol();
    }

    private float GetCurrentWaypointWaitTime()
    {
        if (useWaypointNetwork)
        {
            return lastReachedNetworkWaypoint != null
                ? lastReachedNetworkWaypoint.GetWaitTime(waitAtWaypoint)
                : waitAtWaypoint;
        }

        Transform reachedWaypoint = waypoints != null &&
                                    currentWaypointIndex >= 0 &&
                                    currentWaypointIndex < waypoints.Length
            ? waypoints[currentWaypointIndex]
            : null;

        return reachedWaypoint != null &&
               reachedWaypoint.TryGetComponent(out NPCWaypoint waypoint)
            ? waypoint.GetWaitTime(waitAtWaypoint)
            : waitAtWaypoint;
    }

    private void AdvancePatrol()
    {
        if (!isPatrolling)
            return;

        if (useWaypointNetwork)
        {
            if (lastReachedNetworkWaypoint == navigationDestination)
                navigationDestination = null;

            NPCWaypoint nextWaypoint = ChooseNextStep(blockedDestinationToAvoid);
            if (nextWaypoint == null && blockedDestinationToAvoid != null)
                nextWaypoint = ChooseNextStep(null);

            if (nextWaypoint == null)
            {
                waitRoutine = StartCoroutine(WaitThenAdvance(BlockedRerouteRetryDelay));
                return;
            }

            targetNetworkWaypoint = nextWaypoint;
            blockedDestinationToAvoid = null;
        }
        else if (!TryAdvanceSimplePatrol())
        {
            waitRoutine = StartCoroutine(WaitThenAdvance(BlockedRerouteRetryDelay));
            return;
        }

        MoveToCurrentTarget();
    }

    private void HandleBlocked()
    {
        if (!isPatrolling || isReturningToReroute)
            return;

        if (useWaypointNetwork)
        {
            if (lastReachedNetworkWaypoint == null)
                return;
            blockedDestinationToAvoid = targetNetworkWaypoint;
            targetNetworkWaypoint = lastReachedNetworkWaypoint;
        }
        else
        {
            if (lastReachedSimpleIndex < 0)
                return;
            currentWaypointIndex = lastReachedSimpleIndex;
            patrolDirection *= -1;
        }

        isReturningToReroute = true;
        mover.RetracePatrolSegment(GetCurrentTarget());
    }

    private NPCWaypoint ChooseNextStep(NPCWaypoint excludedFirstStep)
    {
        if (navigationDestination == null)
            return ChooseNeighbour(excludedFirstStep);

        TryFindNextStep(lastReachedNetworkWaypoint, navigationDestination, excludedFirstStep, out NPCWaypoint step);
        return step;
    }

    private bool TryFindNextStep(
        NPCWaypoint start,
        NPCWaypoint destination,
        NPCWaypoint excludedFirstStep,
        out NPCWaypoint nextStep)
    {
        nextStep = null;

        if (start == null || destination == null || start == destination)
            return false;

        Queue<NPCWaypoint> queue = new();
        Dictionary<NPCWaypoint, NPCWaypoint> previous = new();
        queue.Enqueue(start);
        previous.Add(start, null);

        while (queue.Count > 0)
        {
            NPCWaypoint current = queue.Dequeue();
            if (current.Neighbours == null)
                continue;

            foreach (NPCWaypoint neighbour in current.Neighbours)
            {
                if (neighbour == null || previous.ContainsKey(neighbour))
                    continue;

                if (current == start &&
                    (neighbour == excludedFirstStep || mover.IsSegmentBlocked(neighbour.transform)))
                {
                    continue;
                }

                previous.Add(neighbour, current);

                if (neighbour == destination)
                {
                    NPCWaypoint step = destination;
                    while (previous[step] != start)
                        step = previous[step];

                    nextStep = step;
                    return true;
                }

                queue.Enqueue(neighbour);
            }
        }

        return false;
    }

    private NPCWaypoint ChooseNeighbour(NPCWaypoint excludedDestination)
    {
        waypointChoices.Clear();

        if (lastReachedNetworkWaypoint == null || lastReachedNetworkWaypoint.Neighbours == null)
            return null;

        AddNeighbourChoices(previousNetworkWaypoint, excludedDestination);

        // Dead ends may return to the waypoint they came from.
        if (waypointChoices.Count == 0 &&
            previousNetworkWaypoint != null)
        {
            AddNeighbourChoices(null, excludedDestination);
        }

        if (waypointChoices.Count == 0)
            return null;

        return waypointChoices[UnityEngine.Random.Range(0, waypointChoices.Count)];
    }

    private void AddNeighbourChoices(
        NPCWaypoint avoidBacktrackingTo,
        NPCWaypoint excludedDestination)
    {
        foreach (NPCWaypoint neighbour in lastReachedNetworkWaypoint.Neighbours)
        {
            if (neighbour != null &&
                neighbour != avoidBacktrackingTo &&
                neighbour != excludedDestination &&
                !mover.IsSegmentBlocked(neighbour.transform))
            {
                waypointChoices.Add(neighbour);
            }
        }
    }

    private Transform GetCurrentTarget()
    {
        if (useWaypointNetwork)
            return targetNetworkWaypoint != null ? targetNetworkWaypoint.transform : null;

        return currentWaypointIndex >= 0 && waypoints != null && currentWaypointIndex < waypoints.Length
            ? waypoints[currentWaypointIndex]
            : null;
    }

    private void MoveToCurrentTarget()
    {
        Transform target = GetCurrentTarget();
        if (target == null)
        {
            CancelPatrol();
            return;
        }

        mover.MoveAlongPatrolSegment(target);
    }

    private bool TryAdvanceSimplePatrol()
    {
        if (TrySelectSimpleNeighbour(patrolDirection))
            return true;

        if (!TrySelectSimpleNeighbour(-patrolDirection))
            return false;

        patrolDirection *= -1;
        return true;
    }

    private bool TrySelectSimpleNeighbour(int direction)
    {
        if (waypoints == null || waypoints.Length == 0)
            return false;

        int index = currentWaypointIndex;
        for (int i = 1; i < waypoints.Length; i++)
        {
            index += direction;
            if (pingPongPatrol && (index < 0 || index >= waypoints.Length))
                return false;
            index = (index + waypoints.Length) % waypoints.Length;
            if (waypoints[index] == null)
                continue;
            if (mover.IsSegmentBlocked(waypoints[index]))
                return false;

            currentWaypointIndex = index;
            return true;
        }
        return false;
    }
}
