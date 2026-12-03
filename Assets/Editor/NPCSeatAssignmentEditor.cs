using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NPCSeatAssignment))]
public sealed class NPCSeatAssignmentEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        NPCSeatAssignment assignment = (NPCSeatAssignment)target;
        SittableChair chair = assignment.StartingChair;
        Transform seatAnchor = chair != null ? chair.SeatAnchor : null;
        Rigidbody2D body = assignment.GetComponentInParent<Rigidbody2D>();
        Transform characterRoot = body != null ? body.transform : assignment.transform;
        Transform seatPoint = chair != null ? chair.FindCharacterSeatPoint(characterRoot) : null;

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode ||
                   seatAnchor == null || seatPoint == null || EditorUtility.IsPersistent(seatAnchor)))
        {
            string pointName = seatPoint != null ? seatPoint.name : "SeatPoint";
            if (GUILayout.Button($"Snap Chair SeatAnchor to NPC {pointName}"))
            {
                Undo.RecordObject(seatAnchor, "Snap Chair SeatAnchor to NPC SeatPoint");
                seatAnchor.position = chair.GetCharacterSeatPointPosition(characterRoot, seatPoint);
                PrefabUtility.RecordPrefabInstancePropertyModifications(seatAnchor);
            }
        }
    }
}
