using UnityEngine;
using UnityEngine.UI;

public class TabController : MonoBehaviour
{
    [SerializeField] private GameObject[] pages;
    [SerializeField] private Sprite inactiveTabSprite;
    [SerializeField] private Sprite activeTabSprite;
    [SerializeField] private Image[] tabImages = System.Array.Empty<Image>();

    private void OnEnable()
    {
        RefreshTabSprites();
    }

    public void ActivateTab(int tabNo)
    {
        if (tabNo < 0 || tabNo >= pages.Length)
        {
            Debug.LogWarning($"Tab index {tabNo} is outside the configured page range.", this);
            return;
        }

        foreach (GameObject page in pages)
        {
            page.SetActive(false);
        }

        pages[tabNo].SetActive(true);
        RefreshTabSprites();
    }

    private void RefreshTabSprites()
    {
        for (int i = 0; i < Mathf.Min(tabImages.Length, pages.Length); i++)
        {
            tabImages[i].sprite = pages[i].activeSelf ? activeTabSprite : inactiveTabSprite;
        }
    }
}
