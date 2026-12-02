using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(AudioVolumeSource))]
public sealed class MansionRoomAudio : MonoBehaviour
{
    [SerializeField] private Rigidbody2D player;
    [SerializeField] private Collider2D[] areas;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.75f;

    private AudioSource source;
    private AudioVolumeSource volume;
    private float gain;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        volume = GetComponent<AudioVolumeSource>();
    }

    private void LateUpdate()
    {
        bool shouldPlay = player != null && player.gameObject.activeInHierarchy &&
                          !MinigameTransitionController.IsTransitionActive &&
                          IsInsideArea(player.position);
        float targetGain = shouldPlay ? 1f : 0f;
        gain = Mathf.MoveTowards(gain, targetGain, Time.unscaledDeltaTime / fadeDuration);

        float sceneGain = ScreenFade.Instance != null ? ScreenFade.Instance.SceneAudioGain : 1f;
        volume.SetGain(gain * sceneGain);

        if (shouldPlay && !source.isPlaying)
            source.Play();
        else if (gain <= 0f && source.isPlaying)
            source.Stop();
    }

    private bool IsInsideArea(Vector2 position)
    {
        foreach (Collider2D area in areas)
        {
            if (area != null && area.OverlapPoint(position))
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        gain = 0f;
        source.Stop();
    }
}
