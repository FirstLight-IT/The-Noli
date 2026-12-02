using System;
using UnityEngine;

public sealed class GreetingEtiquetteCharacterVisual : MinigameCharacterVisual
{
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [SerializeField] private Sprite[] idleFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] talkingFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] agreeFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] disagreeFrames = Array.Empty<Sprite>();

    protected override Sprite[] IdleFrames => idleFrames;
    protected override float FramesPerSecond => framesPerSecond;

    public void Talk() => PlayLoop(talkingFrames);

    public float React(bool agreed) => PlayOnce(agreed ? agreeFrames : disagreeFrames);
}
