using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(AudioVolumeSource))]
public sealed class MinigameMusic : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.4f;

    private AudioSource source;
    private AudioVolumeSource volume;
    private float gain;
    private bool fadingOut;

    private static float ScreenGain => ScreenFade.Instance != null ? ScreenFade.Instance.SceneAudioGain : 1f;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        volume = GetComponent<AudioVolumeSource>();
        volume.SetGain(0f);
    }

    private void Start()
    {
        source.Play();
    }

    private void LateUpdate()
    {
        float target = fadingOut ? 0f : 1f;
        gain = Mathf.MoveTowards(gain, target, Time.unscaledDeltaTime / fadeDuration);
        volume.SetGain(fadingOut ? gain : gain * ScreenGain);
    }

    public IEnumerator FadeOut()
    {
        gain *= ScreenGain;
        fadingOut = true;
        while (gain > 0f && isActiveAndEnabled)
            yield return null;

        source.Stop();
    }
}
