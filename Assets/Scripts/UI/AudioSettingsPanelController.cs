using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AudioSettingsPanelController : MonoBehaviour
{
    [SerializeField] private AudioSettingsScope scope = AudioSettingsScope.Gameplay;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;
    [SerializeField] private TMP_Dropdown languageDropdown;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private void Awake()
    {
        if (scope == AudioSettingsScope.MainMenu)
            GameAudioSettings.EndGameplaySession();
        else
            GameAudioSettings.BeginGameplaySession();

        if (!TryValidate())
        {
            enabled = false;
            return;
        }

        if (openButton != null)
            openButton.onClick.AddListener(Open);

        closeButton.onClick.AddListener(Close);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        BindLanguageDropdown();
        RefreshValues();
        panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (openButton != null)
            openButton.onClick.RemoveListener(Open);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(SetMusicVolume);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(SetSfxVolume);

        if (languageDropdown != null)
            languageDropdown.onValueChanged.RemoveListener(SetLanguage);
    }

    public void Open()
    {
        RefreshValues();
        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();
    }

    public void Close()
    {
        panelRoot.SetActive(false);
    }

    private void SetMusicVolume(float volume)
    {
        GameAudioSettings.SetVolume(scope, GameAudioChannel.Music, volume);
        UpdateValueText(musicValueText, volume);
    }

    private void SetSfxVolume(float volume)
    {
        GameAudioSettings.SetVolume(scope, GameAudioChannel.Sfx, volume);
        UpdateValueText(sfxValueText, volume);
    }

    private void RefreshValues()
    {
        float musicVolume = GameAudioSettings.GetVolume(scope, GameAudioChannel.Music);
        float sfxVolume = GameAudioSettings.GetVolume(scope, GameAudioChannel.Sfx);
        musicSlider.SetValueWithoutNotify(musicVolume);
        sfxSlider.SetValueWithoutNotify(sfxVolume);
        UpdateValueText(musicValueText, musicVolume);
        UpdateValueText(sfxValueText, sfxVolume);

        if (languageDropdown != null)
        {
            languageDropdown.SetValueWithoutNotify(GameLanguage.CurrentCode == "fil" ? 1 : 0);
            languageDropdown.RefreshShownValue();
        }
    }

    private void BindLanguageDropdown()
    {
        if (languageDropdown == null)
            return;

        languageDropdown.onValueChanged.RemoveListener(SetLanguage);
        languageDropdown.ClearOptions();
        languageDropdown.AddOptions(new List<TMP_Dropdown.OptionData>
        {
            new("English"),
            new("Filipino")
        });
        languageDropdown.onValueChanged.AddListener(SetLanguage);
    }

    private static void SetLanguage(int selectedIndex)
    {
        GameLanguage.Set(selectedIndex == 1 ? "fil" : "en");
    }

    private bool TryValidate()
    {
        bool valid = panelRoot != null && closeButton != null && musicSlider != null &&
                     sfxSlider != null && musicValueText != null && sfxValueText != null &&
                     (scope != AudioSettingsScope.MainMenu || languageDropdown != null);
        if (!valid)
            Debug.LogError("Settings Panel has unassigned UI references.", this);

        return valid;
    }

    private static void UpdateValueText(TMP_Text label, float value)
    {
        label.SetText($"{Mathf.RoundToInt(value * 100f)}%");
    }
}
