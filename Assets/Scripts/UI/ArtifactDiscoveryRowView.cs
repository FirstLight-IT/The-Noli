using TMPro;
using UnityEngine;

public sealed class ArtifactDiscoveryRowView : MonoBehaviour
{
    [SerializeField] private TMP_Text artifactNameText;
    [SerializeField] private TMP_Text discoveryRateText;

    public void Bind(string artifactName, string discoveryRate)
    {
        artifactNameText?.SetText(artifactName ?? string.Empty);
        discoveryRateText?.SetText(discoveryRate ?? string.Empty);
    }
}
