using System;
using UnityEngine;

public sealed class KeepingComposureCharacterVisual : MinigameCharacterVisual
{
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [SerializeField] private Sprite[] bandOneFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] bandTwoFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] bandThreeFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] bandFourFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] victoryFrames = Array.Empty<Sprite>();

    private Sprite[] bandFrames;

    protected override Sprite[] IdleFrames => bandFrames ?? bandTwoFrames;
    protected override float FramesPerSecond => framesPerSecond;

    public void ShowComposure(int percentage)
    {
        bandFrames = percentage switch
        {
            <= 25 => bandOneFrames,
            <= 50 => bandTwoFrames,
            <= 75 => bandThreeFrames,
            _ => bandFourFrames
        };
        PlayLoop(bandFrames);
    }

    public float PlayVictoryReaction() => PlayOnce(victoryFrames);
}
