using UnityEngine;
using UnityEngine.U2D;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(SpriteShapeController))]
[DisallowMultipleComponent]
[AddComponentMenu("Rendering/Furniture Shadow Shape")]
public sealed class FurnitureShadowShape : MonoBehaviour
{
    public enum Shape
    {
        Isometric,
        Circle
    }

    [SerializeField] private Shape currentShape;
    [SerializeField, HideInInspector] private Spline isometricSpline = new Spline();
    [SerializeField, HideInInspector] private Spline circleSpline = new Spline();

    public Shape CurrentShape => currentShape;

    private void Awake() => SyncVisibility();

    private void OnEnable() => SyncVisibility();

    private void OnDisable() => SyncVisibility(false);

    internal void SyncVisibility() => SyncVisibility(isActiveAndEnabled);

    private void SyncVisibility(bool active)
    {
        if (!TryGetComponent<SpriteShapeRenderer>(out var renderer))
            return;

        renderer.forceRenderingOff = !active;
        if (renderer.enabled == enabled)
            return;

        renderer.enabled = enabled;
#if UNITY_EDITOR
        if (!Application.IsPlaying(gameObject))
        {
            if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            EditorUtility.SetDirty(renderer);
        }
#endif
    }

    public void SetShape(Shape shape)
    {
        if (shape == currentShape)
            return;

        var controller = GetComponent<SpriteShapeController>();
        var activeSpline = controller.spline;
        var leavingSpline = currentShape == Shape.Isometric ? isometricSpline : circleSpline;
        var enteringSpline = shape == Shape.Isometric ? isometricSpline : circleSpline;

        // Copy the full spline so custom corners and tangent edits survive switching shapes.
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(activeSpline), leavingSpline);
        if (shape == Shape.Circle && enteringSpline.GetPointCount() == 0)
            CreateCircle(activeSpline, enteringSpline);

        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(enteringSpline), activeSpline);
        currentShape = shape;
        controller.RefreshSpriteShape();
    }

    private static void CreateCircle(Spline source, Spline circle)
    {
        var bounds = new Bounds(Vector3.zero, Vector3.one);
        if (source.GetPointCount() > 0)
        {
            bounds = new Bounds(source.GetPosition(0), Vector3.zero);
            for (int i = 1; i < source.GetPointCount(); i++)
                bounds.Encapsulate(source.GetPosition(i));
        }

        var center = bounds.center;
        float radius = Mathf.Max(0.05f, Mathf.Max(bounds.extents.x, bounds.extents.y));
        float handle = radius * 0.55228475f;
        AddCirclePoint(circle, center + Vector3.up * radius, Vector3.right * handle);
        AddCirclePoint(circle, center + Vector3.right * radius, Vector3.down * handle);
        AddCirclePoint(circle, center + Vector3.down * radius, Vector3.left * handle);
        AddCirclePoint(circle, center + Vector3.left * radius, Vector3.up * handle);
        circle.isOpenEnded = false;
    }

    private static void AddCirclePoint(Spline circle, Vector3 position, Vector3 outgoingTangent)
    {
        int index = circle.GetPointCount();
        circle.InsertPointAt(index, position);
        circle.SetCorner(index, false);
        circle.SetTangentMode(index, ShapeTangentMode.Continuous);
        circle.SetLeftTangent(index, -outgoingTangent);
        circle.SetRightTangent(index, outgoingTangent);
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(FurnitureShadowShape))]
internal sealed class FurnitureShadowShapeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var shadow = (FurnitureShadowShape)target;
        // Unity doesn't dispatch enable callbacks when the object is inactive in the hierarchy.
        shadow.SyncVisibility();
        var shape = (FurnitureShadowShape.Shape)EditorGUILayout.EnumPopup("Shape", shadow.CurrentShape);
        if (shape == shadow.CurrentShape)
            return;

        var controller = shadow.GetComponent<SpriteShapeController>();
        Undo.RecordObjects(new Object[] { shadow, controller }, "Change Furniture Shadow Shape");
        shadow.SetShape(shape);
        if (PrefabUtility.IsPartOfPrefabInstance(shadow))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(shadow);
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
        }

        SceneView.RepaintAll();
    }
}
#endif
