using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class MansionRoomLabel : MonoBehaviour
{
    [Serializable]
    private struct Room
    {
        public string displayName;
        public Collider2D boundary;
    }

    [SerializeField] private Rigidbody2D player;
    [SerializeField] private Room[] rooms;
    [SerializeField] private string defaultLocation = "Mansion";

    private TextMeshProUGUI label;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
    }

    private void LateUpdate()
    {
        bool showLabel = player != null && player.gameObject.activeInHierarchy &&
                         !PauseMenuController.IsPaused && !InventoryController.IsJournalOpen &&
                         !MinigameTransitionController.IsTransitionActive;
        string location = showLabel ? GetLocation(player.position) : string.Empty;
        if (label.text != location)
            label.text = location;
    }

    private string GetLocation(Vector2 position)
    {
        foreach (Room room in rooms)
        {
            if (room.boundary != null && room.boundary.isActiveAndEnabled && room.boundary.OverlapPoint(position))
                return room.displayName;
        }

        return defaultLocation;
    }
}
