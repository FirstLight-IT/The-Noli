using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public abstract class MinigameCharacterVisual : MonoBehaviour
{
    protected abstract Sprite[] IdleFrames { get; }
    protected abstract float FramesPerSecond { get; }

    private Image image;
    private Sprite restPose;
    private Sprite[] currentFrames;
    private double startedAt;
    private bool playingReaction;

    protected void Awake()
    {
        image = GetComponent<Image>();
        restPose = image.sprite;
    }

    protected void OnEnable()
    {
        playingReaction = false;
        StartFrames(IdleFrames);
    }

    public void ResetPose()
    {
        if (!isActiveAndEnabled)
            return;

        playingReaction = false;
        StartFrames(IdleFrames);
    }

    protected void PlayLoop(Sprite[] frames)
    {
        if (!isActiveAndEnabled || frames == null || frames.Length == 0 ||
            (!playingReaction && currentFrames == frames))
        {
            return;
        }

        playingReaction = false;
        StartFrames(frames);
    }

    protected float PlayOnce(Sprite[] frames)
    {
        if (!isActiveAndEnabled || frames == null || frames.Length == 0)
            return 0f;

        playingReaction = true;
        StartFrames(frames);
        return frames.Length / Mathf.Max(1f, FramesPerSecond);
    }

    protected void Update()
    {
        double now = Time.unscaledTimeAsDouble;
        if (currentFrames == null || currentFrames.Length == 0)
            return;

        double elapsedFrames = (now - startedAt) * Mathf.Max(1f, FramesPerSecond);
        if (playingReaction && elapsedFrames >= currentFrames.Length)
        {
            ResetPose();
            return;
        }

        Display(currentFrames[(int)(elapsedFrames % currentFrames.Length)]);
    }

    private void StartFrames(Sprite[] frames)
    {
        currentFrames = frames;
        startedAt = Time.unscaledTimeAsDouble;
        Display(frames != null && frames.Length > 0 ? frames[0] : restPose);
    }

    private void Display(Sprite frame)
    {
        Sprite sprite = frame != null ? frame : restPose;
        if (image.sprite != sprite)
            image.sprite = sprite;
    }
}
