using System;
using UnityEngine;

[DefaultExecutionOrder(-300)]
public class PlayerCharacter : MonoBehaviour
{
    private const string DialogueCameraFocusName = "Dialogue Camera Focus";
    private static readonly Vector3 DefaultDialogueCameraFocusOffset = new(0f, 2.35f, 0f);

    public static PlayerCharacter Instance { get; private set; }
    public static event Action<NPCInfoSO> OnCharacterChanged;

    [SerializeField] private NPCInfoSO currentCharacter;
    [SerializeField] private Animator characterAnimator;
    [Tooltip("Camera framing point used while the player character is speaking. This is separate from the normal camera follow pivot and character-facing target.")]
    [SerializeField] private Transform dialogueCameraFocus;

    public NPCInfoSO CurrentCharacter => currentCharacter;
    public Transform DialogueCameraFocus => dialogueCameraFocus;

    private void Awake()
    {
        EnsureDialogueCameraFocus();

        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one Player Character can be active at a time.", this);
            enabled = false;
            return;
        }

        Instance = this;

        if (currentCharacter == null)
        {
            Debug.LogError("Player Character needs a character data asset.", this);
            return;
        }

        ApplyCharacterAppearance(currentCharacter);
    }

    private void EnsureDialogueCameraFocus()
    {
        if (dialogueCameraFocus != null)
            return;

        Transform existingFocus = transform.Find(DialogueCameraFocusName);
        if (existingFocus != null)
        {
            dialogueCameraFocus = existingFocus;
            return;
        }

        dialogueCameraFocus = ConfigureDialogueCameraFocus(
            new GameObject(DialogueCameraFocusName).transform);
    }

    private Transform ConfigureDialogueCameraFocus(Transform focus)
    {
        focus.SetParent(transform, false);
        focus.localPosition = DefaultDialogueCameraFocusOffset;
        focus.localRotation = Quaternion.identity;
        focus.localScale = Vector3.one;
        return focus;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetCharacter(NPCInfoSO character)
    {
        if (character == null)
            return;

        bool characterChanged = character != currentCharacter;
        currentCharacter = character;
        ApplyCharacterAppearance(currentCharacter);

        if (characterChanged)
            OnCharacterChanged?.Invoke(currentCharacter);
    }

    private void ApplyCharacterAppearance(NPCInfoSO character)
    {
        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>(true);

        if (characterAnimator == null || character.PlayerAnimatorController == null)
            return;

        characterAnimator.runtimeAnimatorController = character.PlayerAnimatorController;
    }
}
