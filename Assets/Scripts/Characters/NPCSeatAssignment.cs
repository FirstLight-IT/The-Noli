using UnityEngine;

[DisallowMultipleComponent]
public sealed class NPCSeatAssignment : MonoBehaviour
{
    [Tooltip("Optional chair this NPC should occupy whenever this chapter variant is active.")]
    [SerializeField] private SittableChair startingChair;

    private SittableChair occupiedChair;
    private bool hasStarted;

    public SittableChair StartingChair => startingChair;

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
