using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class NPCIdlePreview
{
    static NPCIdlePreview()
    {
        EditorApplication.hierarchyChanged += QueueRefresh;
        EditorApplication.projectChanged += QueueRefresh;
        EditorSceneManager.sceneOpened += (_, _) => QueueRefresh();
        PrefabStage.prefabStageOpened += _ => QueueRefresh();
        ObjectChangeEvents.changesPublished += OnObjectsChanged;
        Undo.undoRedoPerformed += QueueRefresh;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                QueueRefresh();
        };

        QueueRefresh();
    }

    private static void OnObjectsChanged(ref ObjectChangeEventStream changes)
    {
        for (int index = 0; index < changes.length; index++)
        {
            ObjectChangeKind kind = changes.GetEventType(index);
            if (kind == ObjectChangeKind.ChangeGameObjectOrComponentProperties)
            {
                changes.GetChangeGameObjectOrComponentPropertiesEvent(index, out var change);
                Object changed = EditorUtility.EntityIdToObject(change.entityId);
                if (changed is not (NPC or AmbientNPC or NPCMover or Animator or SpriteRenderer))
                    continue;
            }
            else if (kind != ObjectChangeKind.UpdatePrefabInstances &&
                     kind != ObjectChangeKind.ChangeGameObjectStructure)
            {
                continue;
            }

            QueueRefresh();
            return;
        }
    }

    private static void QueueRefresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EditorApplication.delayCall -= RefreshLoadedNPCs;
        EditorApplication.delayCall += RefreshLoadedNPCs;
    }

    private static void RefreshLoadedNPCs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AnimationMode.InAnimationMode())
            return;

        bool changed = false;
        foreach (NPCMover mover in Resources.FindObjectsOfTypeAll<NPCMover>())
        {
            if (EditorUtility.IsPersistent(mover))
                continue;

            GameObject gameObject = mover.gameObject;
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
                continue;

            if (EditorSceneManager.IsPreviewScene(gameObject.scene))
            {
                PrefabStage stage = PrefabStageUtility.GetPrefabStage(gameObject);
                if (stage == null || !stage.IsPartOfPrefabContents(gameObject))
                    continue;
            }

            changed |= RefreshPreview(mover);
        }

        if (changed)
            SceneView.RepaintAll();
    }

    private static bool RefreshPreview(NPCMover mover)
    {
        Animator animator = mover.GetComponentInChildren<Animator>(true);
        if (animator == null || !animator.TryGetComponent(out SpriteRenderer renderer))
            return false;

        Object facingSource = mover.GetComponent<NPC>();
        if (facingSource == null)
            facingSource = mover.GetComponent<AmbientNPC>();

        using SerializedObject facingSettings = new(facingSource != null ? facingSource : mover);
        SerializedProperty direction = facingSettings.FindProperty(
            facingSource != null ? "defaultIdleDirection" : "defaultFacing");
        Vector2 facing = NPCMover.GetFacingVector((NPCFacingDirection)direction.intValue);

        AnimationClip clip = FindIdleClip(animator.runtimeAnimatorController, facing);
        if (clip == null)
            return false;

        // The NPC Animator's standing-idle clips animate the SpriteRenderer on its own object.
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(
            string.Empty, typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, binding);
        if (frames == null || frames.Length == 0 || frames[0].value is not Sprite sprite)
            return false;

        if (renderer.sprite == sprite && !renderer.flipX)
            return false;

        using SerializedObject preview = new(renderer);
        preview.FindProperty("m_Sprite").objectReferenceValue = sprite;
        preview.FindProperty("m_FlipX").boolValue = false;

        // The preview is derived from the facing setting. Undoing that setting refreshes
        // the sprite through the same path, without adding a second Undo step.
        return preview.ApplyModifiedPropertiesWithoutUndo();
    }

    private static AnimationClip FindIdleClip(RuntimeAnimatorController runtimeController, Vector2 facing)
    {
        AnimatorOverrideController overrides = runtimeController as AnimatorOverrideController;
        AnimatorController controller = (overrides != null
            ? overrides.runtimeAnimatorController
            : runtimeController) as AnimatorController;
        if (controller == null)
            return null;

        AnimatorControllerLayer[] layers = controller.layers;
        if (layers.Length == 0)
            return null;

        Motion motion = layers[0].stateMachine.defaultState?.motion;
        if (motion is BlendTree idleTree)
        {
            motion = null;
            foreach (ChildMotion child in idleTree.children)
            {
                if (child.position != facing)
                    continue;

                motion = child.motion;
                break;
            }
        }

        if (motion is not AnimationClip clip)
            return null;

        return overrides != null ? overrides[clip] ?? clip : clip;
    }
}
