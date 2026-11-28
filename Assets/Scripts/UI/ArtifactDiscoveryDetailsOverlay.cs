using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ArtifactDiscoveryDetailsOverlay : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private Button closeButton;

    private readonly List<ArtifactDiscoveryRowView> rows = new();

    private void Awake()
    {
        closeButton?.onClick.AddListener(Hide);
    }

    public void Show(
        string chapterLabel,
        TextAsset catalogJson,
        IReadOnlyList<ArtifactDiscoveryAggregate> aggregates,
        int detailParticipantCount)
    {
        ClearRows();

        List<ArtifactCatalogDisplayEntry> catalog = ArtifactJson.GetDisplayEntries(
            catalogJson,
            GameLanguage.CurrentCode);
        Dictionary<string, ArtifactDiscoveryAggregate> aggregateById = new(
            StringComparer.OrdinalIgnoreCase);
        if (aggregates != null)
        {
            foreach (ArtifactDiscoveryAggregate aggregate in aggregates)
            {
                if (aggregate != null && !string.IsNullOrWhiteSpace(aggregate.artifactId))
                    aggregateById[aggregate.artifactId.Trim()] = aggregate;
            }
        }

        titleText?.SetText($"{chapterLabel.ToUpperInvariant()} — ARTIFACT DISCOVERY");
        summaryText?.SetText(detailParticipantCount > 0
            ? $"Based on {detailParticipantCount} detailed participant upload" +
              (detailParticipantCount == 1 ? string.Empty : "s") +
              $" • {catalog.Count} current catalog artifact" +
              (catalog.Count == 1 ? string.Empty : "s")
            : "Detailed per-artifact data has not been uploaded for this chapter yet.");

        if (contentRoot != null && rowPrefab != null)
        {
            for (int index = 0; index < catalog.Count; index++)
            {
                ArtifactCatalogDisplayEntry entry = catalog[index];
                aggregateById.TryGetValue(
                    entry.ArtifactId,
                    out ArtifactDiscoveryAggregate aggregate);
                int discoveries = aggregate?.discoveryCount ?? 0;
                string rate = detailParticipantCount > 0
                    ? $"{discoveries * 100d / detailParticipantCount:0.#}% ({discoveries}/{detailParticipantCount})"
                    : "—";

                GameObject rowObject = Instantiate(rowPrefab, contentRoot, false);
                ArtifactDiscoveryRowView row = rowObject.GetComponent<ArtifactDiscoveryRowView>();
                if (row == null)
                {
                    Destroy(rowObject);
                    continue;
                }
                row.name = $"Artifact Discovery Row {index + 1}";
                row.Bind(entry.DisplayName, rate);
                rows.Add(row);
            }
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (scrollRect != null && contentRoot != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        closeButton?.onClick.RemoveListener(Hide);
    }

    private void ClearRows()
    {
        foreach (ArtifactDiscoveryRowView row in rows)
        {
            if (row == null)
                continue;

            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        rows.Clear();
    }
}
