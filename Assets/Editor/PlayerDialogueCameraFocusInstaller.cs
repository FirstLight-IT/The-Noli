using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PlayerDialogueCameraFocusInstaller
{
    private const string FocusName = "Dialogue Camera Focus";
    private static readonly Vector3 DefaultOffset = new(0f, 2.35f, 0f);

    static PlayerDialogueCameraFocusInstaller()
    {
        EditorApplication.delayCall += EnsureScenePlayerPivot;
    }

    private static void EnsureScenePlayerPivot()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        foreach (PlayerCharacter player in Object.FindObjectsByType<PlayerCharacter>(
                     FindObjectsInactive.Include))
        {
            if (player == null || !player.gameObject.scene.IsValid())
                continue;

            SerializedObject serializedPlayer = new(player);
            SerializedProperty focusProperty = serializedPlayer.FindProperty("dialogueCameraFocus");
            if (focusProperty.objectReferenceValue != null)
                continue;

            Transform focus = player.transform.Find(FocusName);
            if (focus == null)
            {
                GameObject focusObject = new(FocusName);
                Undo.RegisterCreatedObjectUndo(
                    focusObject,
                    "Create Player Dialogue Camera Focus");
                Undo.SetTransformParent(
                    focusObject.transform,
                    player.transform,
                    "Parent Player Dialogue Camera Focus");
                focus = focusObject.transform;
                focus.localPosition = DefaultOffset;
                focus.localRotation = Quaternion.identity;
                focus.localScale = Vector3.one;
            }

            focusProperty.objectReferenceValue = focus;
            serializedPlayer.ApplyModifiedProperties();
            EditorUtility.SetDirty(player);
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        }
    }
}
