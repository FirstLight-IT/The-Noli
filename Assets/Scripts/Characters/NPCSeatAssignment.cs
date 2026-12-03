using UnityEngine;

[DisallowMultipleComponent]
public sealed class NPCSeatAssignment : MonoBehaviour
{
    [Tooltip("Optional chair this NPC should occupy whenever this chapter variant is active.")]
    [SerializeField] private SittableChair startingChair;

    private enum SeatPointFacing
    {
        West,
        East
    }

    [Header("Seat Point Authoring")]
    [Tooltip("Facing used when positioning SeatPoint. West means Southwest. East means Southeast.")]
    [SerializeField] private SeatPointFacing southSeatPointFacing;
    [Tooltip("Facing used when positioning SeatPointNorth. West means Northwest. East means Northeast.")]
    [SerializeField] private SeatPointFacing northSeatPointFacing;

    private SittableChair occupiedChair;
    private bool hasStarted;

    public SittableChair StartingChair => startingChair;

    internal bool IsSeatPointAuthoredFacingEast(bool northSeatPoint)
    {
        return (northSeatPoint ? northSeatPointFacing : southSeatPointFacing) == SeatPointFacing.East;
    }

    private void Start()
    {
        hasStarted = true;
        TryTakeAssignedSeat();
    }

    private void OnEnable()
    {
        if (hasStarted)
            TryTakeAssignedSeat();
    }

    private void OnDisable()
    {
        ReleaseAssignedSeat();
    }

    private void TryTakeAssignedSeat()
    {
        if (startingChair == null || occupiedChair != null)
            return;

        if (startingChair.TrySeat(transform))
            occupiedChair = startingChair;
    }

    private void ReleaseAssignedSeat()
    {
        if (occupiedChair == null)
            return;

        occupiedChair.Release(transform);
        occupiedChair = null;
    }
}
