using System;
using UnityEngine;

public enum SocialInterruptionChordResult
{
    Perfect,
    TooEarly,
    WrongChord,
    Miss
}

public sealed class SocialInterruptionCharacterVisual : MinigameCharacterVisual
{
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [SerializeField] private Sprite[] idleFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] perfectFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] tooEarlyFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] wrongChordFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] missFrames = Array.Empty<Sprite>();

    protected override Sprite[] IdleFrames => idleFrames;
    protected override float FramesPerSecond => framesPerSecond;

    public void PlayReaction(SocialInterruptionChordResult result)
    {
        Sprite[] frames = result switch
        {
            SocialInterruptionChordResult.Perfect => perfectFrames,
            SocialInterruptionChordResult.TooEarly => tooEarlyFrames,
            SocialInterruptionChordResult.WrongChord => wrongChordFrames,
            SocialInterruptionChordResult.Miss => missFrames,
            _ => null
        };
        PlayOnce(frames);
    }
}
