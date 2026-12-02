using UnityEngine;

public sealed class NPCExclamationMarkers : MonoBehaviour
{
    public enum Marker
    {
        None,
        Mission,
        ArtifactHint,
        MeetCharacter
    }

    [SerializeField] private GameObject maroonMission;
    [SerializeField] private GameObject yellowArtifactHint;
    [SerializeField] private GameObject greenMeetCharacter;

    public void Show(Marker marker)
    {
        if (marker == Marker.None)
            gameObject.SetActive(false);

        maroonMission.SetActive(marker == Marker.Mission);
        yellowArtifactHint.SetActive(marker == Marker.ArtifactHint);
        greenMeetCharacter.SetActive(marker == Marker.MeetCharacter);

        if (marker != Marker.None)
            gameObject.SetActive(true);
    }
}
