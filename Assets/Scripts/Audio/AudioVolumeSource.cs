using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class AudioVolumeSource : MonoBehaviour
{
    [SerializeField] private AudioSettingsScope scope = AudioSettingsScope.Gameplay;
    [SerializeField] private GameAudioChannel channel = GameAudioChannel.Sfx;
    [SerializeField, Range(0f, 1f)] private float baseVolume = 1f;
    [SerializeField, Min(0f), Tooltip("Plays the assigned clip on start when greater than zero. Turn off Play On Awake.")]
    private float startupFadeDuration;
    [SerializeField, Min(0f), Tooltip("Initial playback position in seconds. Later loops start at the beginning.")]
    private float startupTime;

    private AudioSource audioSource;
    private float gain = 1f;
    private Coroutine fadeIn;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        ApplyVolume();
    }

    private void Start()
    {
        if (startupFadeDuration > 0f && audioSource.clip != null)
            PlayWithFadeIn(audioSource.clip, 1f, startupFadeDuration, startupTime);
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

    public static void PlayGameplayOneShot(GameObject owner, ref AudioSource source, AudioClip clip)
    {
        if (clip == null)
            return;

        if (source == null)
            source = CreateGameplaySource(owner).audioSource;

        source.PlayOneShot(clip);
    }

    public static void PlayMinigameFeedback(GameObject owner, ref AudioVolumeSource playback, AudioClip clip)
    {
        if (clip == null)
            return;

        if (playback == null)
            playback = CreateGameplaySource(owner);

        playback.PlayWithFadeIn(clip, targetGain: 0.30f, duration: 0.10f);
    }

    private static AudioVolumeSource CreateGameplaySource(GameObject owner)
    {
        AudioSource source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return owner.AddComponent<AudioVolumeSource>();
    }

    private void PlayWithFadeIn(AudioClip clip, float targetGain, float duration, float startTime = 0f)
    {
        if (fadeIn != null)
            StopCoroutine(fadeIn);

        audioSource.Stop();
        SetGain(0f);
        audioSource.clip = clip;
        if (startTime > 0f && startTime < clip.length)
            audioSource.timeSamples = (int)(startTime * clip.frequency);
        audioSource.Play();
        fadeIn = StartCoroutine(FadeIn(targetGain, duration));
    }

    private IEnumerator FadeIn(float targetGain, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            SetGain(Mathf.Lerp(0f, targetGain, elapsed / duration));
        }

        fadeIn = null;
    }

    public void SetGain(float value)
    {
        if (gain == value)
            return;

        gain = value;
        ApplyVolume();
    }

    public void ApplyVolume()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.volume = baseVolume * gain * GameAudioSettings.GetVolume(scope, channel);
    }
}
