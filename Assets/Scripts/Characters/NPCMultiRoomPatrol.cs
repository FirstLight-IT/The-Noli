using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(NPCMover), typeof(NPCPatrol), typeof(NPCFixedRoute))]
public class NPCMultiRoomPatrol : MonoBehaviour
{
    public event Action<string> RoomChanged;

    [Serializable]
    private class RoomStage
    {
        [Tooltip("Used only to make the schedule easier to read in the Inspector.")]
        public string roomName = string.Empty;

        [Tooltip("The first waypoint used when this room becomes active.")]
        public NPCWaypoint startingWaypoint = null;

        [Tooltip("After the room timer expires, the NPC follows the waypoint network to this exit.")]
        public NPCWaypoint exitWaypoint = null;

        [Min(0f)] public float minimumPatrolSeconds = 20f;
        [Min(0f)] public float maximumPatrolSeconds = 40f;

        [Tooltip("Ordered fixed-route points leading from this room to the next room. Door points are supported.")]
        public Transform[] routeToNextRoom = Array.Empty<Transform>();

        public float GetPatrolDuration()
        {
            float minimum = Mathf.Max(0f, minimumPatrolSeconds);
            float maximum = Mathf.Max(minimum, maximumPatrolSeconds);
            return UnityEngine.Random.Range(minimum, maximum);
        }
    }

    [Header("Schedule")]
    [SerializeField] private bool beginOnStart = true;
    [SerializeField] private bool loopSchedule = true;
    [SerializeField] private RoomStage[] rooms = Array.Empty<RoomStage>();

    private NPCPatrol patrol;
    private NPCFixedRoute fixedRoute;
    private Coroutine roomTimerRoutine;
    private int currentRoomIndex;
    private bool isRunning;
    private bool mayLeaveCurrentRoom;
    private bool isTransitioning;

    public bool IsRunning => isRunning;
    public int CurrentRoomIndex => currentRoomIndex;
    public string CurrentRoomID =>
        !isRunning || isTransitioning || rooms == null ||
        currentRoomIndex < 0 || currentRoomIndex >= rooms.Length
            ? string.Empty
            : NormalizeRoomID(rooms[currentRoomIndex].roomName);

    private void Awake()
    {
        patrol = GetComponent<NPCPatrol>();
        fixedRoute = GetComponent<NPCFixedRoute>();
    }

    private void OnEnable()
    {
        patrol.WaypointReached += HandleWaypointReached;
        fixedRoute.RouteCompleted += HandleTransitionCompleted;
    }

    private void Start()
    {
        if (beginOnStart)
            BeginSchedule();
    }

    private void OnDisable()
    {
        patrol.WaypointReached -= HandleWaypointReached;
        fixedRoute.RouteCompleted -= HandleTransitionCompleted;

        if (roomTimerRoutine != null)
            StopCoroutine(roomTimerRoutine);

        roomTimerRoutine = null;
        isRunning = false;
        mayLeaveCurrentRoom = false;
        isTransitioning = false;
    }

    public void BeginSchedule()
    {
        if (!ValidateSchedule())
            return;

        if (roomTimerRoutine != null)
            StopCoroutine(roomTimerRoutine);

        currentRoomIndex = 0;
        isRunning = true;
        isTransitioning = false;
        BeginCurrentRoom();
    }

    public void StopSchedule()
    {
        if (roomTimerRoutine != null)
            StopCoroutine(roomTimerRoutine);

        roomTimerRoutine = null;
        isRunning = false;
        mayLeaveCurrentRoom = false;
        isTransitioning = false;
        RoomChanged?.Invoke(string.Empty);
    }

    private void BeginCurrentRoom()
    {
        RoomStage room = rooms[currentRoomIndex];
        mayLeaveCurrentRoom = false;
        isTransitioning = false;
        patrol.BeginPatrolAt(room.startingWaypoint);
        RoomChanged?.Invoke(CurrentRoomID);

        if (!HasNextRoom())
            return;

        roomTimerRoutine = StartCoroutine(ArmRoomExitAfterDelay(room.GetPatrolDuration()));
    }

    private IEnumerator ArmRoomExitAfterDelay(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        roomTimerRoutine = null;
        mayLeaveCurrentRoom = true;

        if (IsAtAssignedExit())
        {
            BeginTransition();
            yield break;
        }

        TryDirectPatrolToExit();
    }

    private void HandleWaypointReached(NPCWaypoint waypoint)
    {
        if (!isRunning || !mayLeaveCurrentRoom)
        {
            return;
        }

        if (IsAtAssignedExit())
        {
            BeginTransition();
            return;
        }

        TryDirectPatrolToExit();
    }

    private void TryDirectPatrolToExit()
    {
        RoomStage room = rooms[currentRoomIndex];
        if (room?.exitWaypoint == null || patrol.TrySetNavigationDestination(room.exitWaypoint))
            return;

        Debug.LogError(
            $"{gameObject.name} cannot find a connected waypoint-network route to the " +
            $"assigned {room.roomName} exit.",
            this);
    }

    private bool IsAtAssignedExit()
    {
        if (rooms == null ||
            currentRoomIndex < 0 ||
            currentRoomIndex >= rooms.Length)
        {
            return false;
        }

        RoomStage room = rooms[currentRoomIndex];
        return room != null &&
               room.exitWaypoint != null &&
               patrol.CurrentNetworkWaypoint == room.exitWaypoint;
    }

    private void BeginTransition()
    {
        RoomStage room = rooms[currentRoomIndex];

        mayLeaveCurrentRoom = false;
        isTransitioning = true;
        RoomChanged?.Invoke(string.Empty);
        patrol.ClearNavigationDestination();
        patrol.SuspendPatrol();

        StartCoroutine(BeginFixedRouteAfterArrival(room.routeToNextRoom, room.roomName));
    }

    private IEnumerator BeginFixedRouteAfterArrival(Transform[] transitionRoute, string roomName)
    {
        // WaypointReached is raised from NPCMover.Arrived. Let that entire event
        // finish before enabling NPCFixedRoute, otherwise listener order can make
        // the new route consume the waypoint arrival that started it.
        yield return null;

        if (!isRunning || !isTransitioning)
            yield break;

        if (fixedRoute.TryBeginRoomTransition(transitionRoute))
            yield break;

        Debug.LogError(
            $"{gameObject.name} cannot leave {roomName}: its route to the next room is empty.",
            this);
        patrol.ResumePatrol();
        isRunning = false;
        isTransitioning = false;
    }

    private void HandleTransitionCompleted()
    {
        if (!isRunning || !isTransitioning)
            return;

        currentRoomIndex++;
        if (currentRoomIndex >= rooms.Length)
        {
            if (!loopSchedule)
            {
                isRunning = false;
                return;
            }

            currentRoomIndex = 0;
        }

        BeginCurrentRoom();
    }

    private bool HasNextRoom()
    {
        return loopSchedule || currentRoomIndex < rooms.Length - 1;
    }

    private bool ValidateSchedule()
    {
        if (!patrol.UsesWaypointNetwork)
        {
            Debug.LogError($"{gameObject.name} must enable Use Waypoint Network on NPC Patrol.", this);
            return false;
        }

        if (rooms == null || rooms.Length == 0)
        {
            Debug.LogError($"{gameObject.name} has no multi-room patrol stages.", this);
            return false;
        }

        for (int index = 0; index < rooms.Length; index++)
        {
            RoomStage room = rooms[index];
            if (room == null || room.startingWaypoint == null)
            {
                Debug.LogError($"{gameObject.name} room stage {index + 1} needs a starting waypoint.", this);
                return false;
            }

            if (HasTransitionAfter(index) && room.exitWaypoint == null)
            {
                Debug.LogError($"{gameObject.name} room stage {index + 1} needs an exit waypoint.", this);
                return false;
            }

            if (HasTransitionAfter(index) &&
                (room.routeToNextRoom == null || room.routeToNextRoom.Length == 0))
            {
                Debug.LogError($"{gameObject.name} room stage {index + 1} needs a route to the next room.", this);
                return false;
            }
        }

        return true;
    }

    private bool HasTransitionAfter(int roomIndex)
    {
        return loopSchedule || roomIndex < rooms.Length - 1;
    }

    private static string NormalizeRoomID(string roomName) =>
        string.IsNullOrWhiteSpace(roomName)
            ? string.Empty
            : roomName.Trim().ToLowerInvariant().Replace(' ', '_');
}
