using System;
using UnityEngine;

public enum GameAudioChannel
{
    Music,
    Sfx
}

public enum AudioSettingsScope
{
    Gameplay,
    MainMenu
}

public static class GameAudioSettings
{
    private const string MusicVolumeKey = "TheNoli.Audio.MusicVolume";
    private const string SfxVolumeKey = "TheNoli.Audio.SfxVolume";
    private const float DefaultMusicVolume = 0.8f;
    private const float DefaultSfxVolume = 1f;

    private static bool gameplaySessionActive;
    private static float gameplayMusicVolume;
    private static float gameplaySfxVolume;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        gameplaySessionActive = false;
        gameplayMusicVolume = 0f;
        gameplaySfxVolume = 0f;
        Changed = null;
    }

    public static float MainMenuMusicVolume =>
        Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume));

    public static float MainMenuSfxVolume =>
        Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume));

    public static void BeginGameplaySession()
    {
        if (gameplaySessionActive)
            return;

        gameplayMusicVolume = MainMenuMusicVolume;
        gameplaySfxVolume = MainMenuSfxVolume;
        gameplaySessionActive = true;
        Changed?.Invoke();
    }

    public static void EndGameplaySession()
    {
        if (!gameplaySessionActive)
            return;

        gameplaySessionActive = false;
        Changed?.Invoke();
    }

    public static float GetVolume(AudioSettingsScope scope, GameAudioChannel channel)
    {
        if (scope == AudioSettingsScope.MainMenu)
        {
            return channel == GameAudioChannel.Music
                ? MainMenuMusicVolume
                : MainMenuSfxVolume;
        }

        BeginGameplaySession();
        return channel == GameAudioChannel.Music
            ? gameplayMusicVolume
            : gameplaySfxVolume;
    }

    public static void SetVolume(
        AudioSettingsScope scope,
        GameAudioChannel channel,
        float requestedVolume)
    {
        float volume = Mathf.Clamp01(requestedVolume);

        if (scope == AudioSettingsScope.MainMenu)
        {
            string key = channel == GameAudioChannel.Music ? MusicVolumeKey : SfxVolumeKey;
            float current = channel == GameAudioChannel.Music
                ? MainMenuMusicVolume
                : MainMenuSfxVolume;
            if (Mathf.Approximately(current, volume))
                return;

            PlayerPrefs.SetFloat(key, volume);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return;
        }

        BeginGameplaySession();
        float gameplayCurrent = channel == GameAudioChannel.Music
            ? gameplayMusicVolume
            : gameplaySfxVolume;
        if (Mathf.Approximately(gameplayCurrent, volume))
            return;

        if (channel == GameAudioChannel.Music)
            gameplayMusicVolume = volume;
        else
            gameplaySfxVolume = volume;

        Changed?.Invoke();
    }
}
