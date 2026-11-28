using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public class LongTableIsometricSort : MonoBehaviour, IIsometricSortable, IIsometricSortSeparator
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Header("Orientation")]
    [Tooltip("Mirrors the table artwork, collider, and sorting boundary together.")]
    [SerializeField] private bool flipHorizontally = true;

    [Header("Sorting Boundary")]
    [SerializeField] private Vector2 lineStart = new(-1f, 0f);
    [SerializeField] private Vector2 lineEnd = new(1f, 0f);
    [SerializeField] private bool negativeSideBehind = true;
    [SerializeField] private int orderOffset;
    [Tooltip("Moves the complete sorting boundary up or down without changing its width or angle.")]
    [SerializeField, Range(-10f, 10f)] private float sortPointYOffset;
    [Tooltip("How far the table sorter extends beyond each endpoint.")]
    [SerializeField, Min(0f)] private float separatorEndPadding = 1.5f;
    [Tooltip("How far from either side of the table the specialized sorter affects objects.")]
    [SerializeField, Min(0.1f)] private float separatorSideReach = 3f;

    public MonoBehaviour SortBehaviour => this;
    public SpriteRenderer SortRenderer => spriteRenderer;
    public Vector2 SortAnchor => (WorldLineStart + WorldLineEnd) * 0.5f;
    public int NaturalSortOrder => orderOffset - Mathf.RoundToInt(SortAnchor.y * 10f);
    public int SortOrderSpan => 1;
    public bool DefinesSortBoundary => false;

    private Vector2 SortPointOffset => Vector2.up * sortPointYOffset;
    private Vector2 WorldLineStart => (Vector2)transform.TransformPoint(lineStart) + SortPointOffset;
    private Vector2 WorldLineEnd => (Vector2)transform.TransformPoint(lineEnd) + SortPointOffset;

    private void OnEnable()
    {
        ApplyFlip();
        IsometricSortingSystem.Register(this);
    }

    private void OnDisable() => IsometricSortingSystem.Unregister(this);

    private void LateUpdate()
    {
        ApplyFlip();
        IsometricSortingSystem.SortAll();
    }

    private void OnValidate()
    {
        ApplyFlip();
        IsometricSortingSystem.RequestSort();
    }

    private void ApplyFlip()
    {
        Vector3 scale = transform.localScale;
        float horizontalMagnitude = Mathf.Abs(scale.x);
        if (horizontalMagnitude <= Mathf.Epsilon)
            horizontalMagnitude = 1f;

        scale.x = flipHorizontally ? -horizontalMagnitude : horizontalMagnitude;
        transform.localScale = scale;

        // The root scale handles the complete mirror so the renderer must not
        // apply a second, sprite-only flip.
        if (spriteRenderer != null)
            spriteRenderer.flipX = false;
    }

    public bool TryGetOtherInFront(Vector2 otherAnchor, out bool otherIsInFront)
    {
        return TryClassifyAnchor(otherAnchor, out otherIsInFront);
    }

    public bool TryClassifyAnchor(Vector2 anchor, out bool isInFront)
    {
        Vector2 worldStart = WorldLineStart;
        Vector2 worldEnd = WorldLineEnd;
        Vector2 lineDirection = worldEnd - worldStart;

        if (lineDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            isInFront = false;
            return false;
        }

        if (Mathf.Abs(lineDirection.x) <= Mathf.Epsilon)
        {
            return TryClassifyVerticalBoundary(
                anchor,
                worldStart,
                lineDirection,
                out isInFront);
        }

        Vector2 left = worldStart.x <= worldEnd.x ? worldStart : worldEnd;
        Vector2 right = worldStart.x <= worldEnd.x ? worldEnd : worldStart;

        if (anchor.x < left.x - separatorEndPadding ||
            anchor.x > right.x + separatorEndPadding)
        {
            isInFront = false;
            return false;
        }

        float boundaryX = Mathf.Clamp(anchor.x, left.x, right.x);
        float position = Mathf.InverseLerp(left.x, right.x, boundaryX);
        float boundaryY = Mathf.Lerp(left.y, right.y, position);
        float verticalSide = anchor.y - boundaryY;

        if (Mathf.Abs(verticalSide) > separatorSideReach)
        {
            isInFront = false;
            return false;
        }

        if (Mathf.Abs(verticalSide) <= 0.0001f)
        {
            isInFront = false;
            return true;
        }

        isInFront = negativeSideBehind ? verticalSide < 0f : verticalSide > 0f;
        return true;
    }

    private bool TryClassifyVerticalBoundary(
        Vector2 anchor,
        Vector2 worldStart,
        Vector2 lineDirection,
        out bool isInFront)
    {
        float lineLength = lineDirection.magnitude;
        Vector2 referenceDirection = anchor - worldStart;
        float distanceAlongLine = Vector2.Dot(referenceDirection, lineDirection / lineLength);

        if (distanceAlongLine < -separatorEndPadding ||
            distanceAlongLine > lineLength + separatorEndPadding)
        {
            isInFront = false;
            return false;
        }

        float side = Cross(lineDirection, referenceDirection);
        if (Mathf.Abs(side) / lineLength > separatorSideReach)
        {
            isInFront = false;
            return false;
        }

        if (Mathf.Abs(side) <= 0.0001f)
        {
            isInFront = false;
            return true;
        }

        isInFront = negativeSideBehind ? side < 0f : side > 0f;
        return true;
    }

    private static float Cross(Vector2 first, Vector2 second) =>
        first.x * second.y - first.y * second.x;

    private void OnDrawGizmosSelected()
    {
        Vector3 worldStart = WorldLineStart;
        Vector3 worldEnd = WorldLineEnd;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(worldStart, worldEnd);
        Gizmos.DrawSphere(worldStart, 0.08f);
        Gizmos.DrawSphere(worldEnd, 0.08f);

        Vector2 lineDirection = (Vector2)(worldEnd - worldStart);
        if (lineDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        Vector2 cornerA;
        Vector2 cornerB;
        Vector2 cornerC;
        Vector2 cornerD;

        if (Mathf.Abs(lineDirection.x) > Mathf.Epsilon)
        {
            Vector2 left = worldStart.x <= worldEnd.x ? worldStart : worldEnd;
            Vector2 right = worldStart.x <= worldEnd.x ? worldEnd : worldStart;
            Vector2 paddedLeft = left + Vector2.left * separatorEndPadding;
            Vector2 paddedRight = right + Vector2.right * separatorEndPadding;

            cornerA = paddedLeft + Vector2.up * separatorSideReach;
            cornerB = paddedRight + Vector2.up * separatorSideReach;
            cornerC = paddedRight + Vector2.down * separatorSideReach;
            cornerD = paddedLeft + Vector2.down * separatorSideReach;
        }
        else
        {
            Vector2 along = lineDirection.normalized;
            Vector2 across = new(-along.y, along.x);
            Vector2 paddedStart = (Vector2)worldStart - along * separatorEndPadding;
            Vector2 paddedEnd = (Vector2)worldEnd + along * separatorEndPadding;

            cornerA = paddedStart + across * separatorSideReach;
            cornerB = paddedEnd + across * separatorSideReach;
            cornerC = paddedEnd - across * separatorSideReach;
            cornerD = paddedStart - across * separatorSideReach;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(cornerA, cornerB);
        Gizmos.DrawLine(cornerB, cornerC);
        Gizmos.DrawLine(cornerC, cornerD);
        Gizmos.DrawLine(cornerD, cornerA);
    }
}
