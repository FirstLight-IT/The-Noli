using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class AudioVolumeSource : MonoBehaviour
{
    [SerializeField] private AudioSettingsScope scope = AudioSettingsScope.Gameplay;
    [SerializeField] private GameAudioChannel channel = GameAudioChannel.Sfx;
    [SerializeField, Range(0f, 1f)] private float baseVolume = 1f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        ApplyVolume();
    }

    private void OnEnable()
    {
        GameAudioSettings.Changed += ApplyVolume;
        ApplyVolume();
    }

    private void OnDisable()
    {
        GameAudioSettings.Changed -= ApplyVolume;
    }

    public void ApplyVolume()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.volume = baseVolume * GameAudioSettings.GetVolume(scope, channel);
    }
}
