using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public class TwoPointIsometricSort : MonoBehaviour, IIsometricSortable
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Vector2 lineStart = new(-1f, 0f);
    [SerializeField] private Vector2 lineEnd = new(1f, 0f);
    [SerializeField] private bool negativeSideBehind = true;
    [SerializeField] private int orderOffset;
    [Tooltip("Moves the complete sorting boundary up or down without changing its width or angle.")]
    [SerializeField, Range(-10f, 10f)] private float sortPointYOffset;

    public MonoBehaviour SortBehaviour => this;
    public SpriteRenderer SortRenderer => spriteRenderer;
    public Vector2 SortAnchor => (WorldLineStart + WorldLineEnd) * 0.5f;
    public int NaturalSortOrder => orderOffset - Mathf.RoundToInt(SortAnchor.y * 10f);
    public int SortOrderSpan => 1;
    public bool DefinesSortBoundary => true;

    private Vector2 SortPointOffset => Vector2.up * sortPointYOffset;
    private Vector2 WorldLineStart => (Vector2)transform.TransformPoint(lineStart) + SortPointOffset;
    private Vector2 WorldLineEnd => (Vector2)transform.TransformPoint(lineEnd) + SortPointOffset;

    private void OnEnable() => IsometricSortingSystem.Register(this);

    private void OnDisable() => IsometricSortingSystem.Unregister(this);

    private void LateUpdate() => IsometricSortingSystem.SortAll();

    private void OnValidate() => IsometricSortingSystem.RequestSort();

    public bool TryGetOtherInFront(Vector2 otherAnchor, out bool otherIsInFront)
    {
        Vector2 worldStart = WorldLineStart;
        Vector2 worldEnd = WorldLineEnd;
        Vector2 lineDirection = worldEnd - worldStart;

        if (lineDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            otherIsInFront = false;
            return false;
        }

        Vector2 referenceDirection = otherAnchor - worldStart;

        // For the usual diagonal isometric boundary, the relevant span is the
        // actor's horizontal position over the object, not its perpendicular
        // projection onto the line. The latter incorrectly rejects actors that
        // are clearly above or below a steep/long sprite.
        if (Mathf.Abs(lineDirection.x) > Mathf.Epsilon)
        {
            float positionAlongX = referenceDirection.x / lineDirection.x;
            if (positionAlongX < 0f || positionAlongX > 1f)
            {
                Vector2 nearestEnd = positionAlongX < 0f ? worldStart : worldEnd;
                otherIsInFront = otherAnchor.y < nearestEnd.y;
                return true;
            }
        }
        else
        {
            float positionAlongY = referenceDirection.y / lineDirection.y;
            if (positionAlongY < 0f || positionAlongY > 1f)
            {
                Vector2 nearestEnd = positionAlongY < 0f ? worldStart : worldEnd;
                otherIsInFront = otherAnchor.y < nearestEnd.y;
                return true;
            }
        }

        float side = lineDirection.x * referenceDirection.y -
                     lineDirection.y * referenceDirection.x;

        otherIsInFront = negativeSideBehind ? side < 0f : side > 0f;
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 worldStart = WorldLineStart;
        Vector3 worldEnd = WorldLineEnd;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(worldStart, worldEnd);
        Gizmos.DrawSphere(worldStart, 0.08f);
        Gizmos.DrawSphere(worldEnd, 0.08f);

    }
}
