using UnityEditor;
using UnityEngine;

internal static class MinigameMusicBuilder
{
    public static void Create(int trackNumber)
    {
        string path = $"Assets/Audio/Minigam-Music/Minigame-{trackNumber}.mp3";
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogWarning($"Could not load the minigame music at {path}.");
            return;
        }

        GameObject music = new("Minigame Music", typeof(AudioSource), typeof(AudioVolumeSource), typeof(MinigameMusic));
        AudioSource source = music.GetComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0f;

        SerializedObject settings = new(music.GetComponent<AudioVolumeSource>());
        settings.FindProperty("channel").enumValueIndex = (int)GameAudioChannel.Music;
        settings.FindProperty("baseVolume").floatValue = 0.35f;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
