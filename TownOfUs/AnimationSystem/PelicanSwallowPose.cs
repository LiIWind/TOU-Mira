namespace TownOfUs.AnimationSystem;

/// <summary>One second of motion, in units of the Pelican's sprite height. Y points up.</summary>
internal readonly struct PelicanSwallowPose
{
    internal const int FrameCount = 8;
    private readonly float _bend;
    private readonly float _arch;

    internal readonly float HeadX;
    internal readonly float HeadY;
    internal readonly float Width;
    internal readonly float Height;
    internal readonly float Eaten;
    internal readonly int MouthFrame;

    internal PelicanSwallowPose(float time, float x, float y, float side, float victimSize)
    {
        float Ease(float from, float to)
        {
            var t = Math.Clamp((time - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        var crouch = Ease(0f, .065f) * (1f - Ease(.065f, .14f));
        var lift = Ease(.055f, .235f) * (1f - Ease(.79f, .99f));
        var reach = Ease(.06f, .315f) * (1f - Ease(.68f, .94f));
        var dive = Ease(.32f, .49f) * (1f - Ease(.57f, .74f));
        var open = Ease(.135f, .315f) * (1f - Ease(.46f, .555f));
        var gulp = Ease(.48f, .565f) * (1f - Ease(.565f, .715f));
        Eaten = Ease(.395f, .545f);
        MouthFrame = time is > .075f and < .795f ? (int)MathF.Round(open * (FrameCount - 1)) : -1;
        Width = 1f + .13f * crouch + .13f * open + .16f * gulp;
        Height = 1f - .12f * crouch + .045f * lift - .11f * gulp;

        // Pass beside a player directly above us. During the bite X is locked to the victim,
        // even if the Pelican is moving. The mouth sits below the centre of the head.
        var clearance = Math.Clamp(1f - Math.Abs(x) / 1.42f, 0f, 1f);
        var swing = Math.Clamp(y, 0f, 1f) * MathF.Sin(MathF.PI * reach);
        // For a lower target, rise first and swing out past our own feet on the way down.
        var lower = Math.Clamp(-y, 0f, 1f);
        var around = Ease(.115f, .29f) * (1f - Ease(.32f, .435f)) +
                     Ease(.615f, .735f) * (1f - Ease(.75f, .91f));
        HeadX = x * reach + side * clearance * (swing + .89f * lower * around);
        var hover = (.55f + .49f * victimSize + Math.Max(0f, y)) * lift +
                    Math.Min(y, 0f) * Ease(.2f, .35f) * (1f - Ease(.71f, .82f)) * .64f;
        HeadY = hover * (1f - dive) + (y + .17f) * dive - .075f * crouch;

        // Bow out to one side for near-vertical targets instead of folding through the feet.
        _bend = side * 1.16f * clearance * reach;
        _arch = Math.Max(HeadY + .09f, 0f) + (.15f + .65f * dive) * reach;
    }

    internal (float X, float Y) Spine(float u)
    {
        const float hip = -.07f;
        var end = HeadY + .09f;
        var v = 1f - u;
        var control = _arch + (hip * v + end * u - _arch) * Math.Abs(_bend) * .65f;
        return (HeadX * u * u * (3f - 2f * u) + _bend * MathF.Sin(MathF.PI * u),
            hip * v * v * v + 3f * v * u * control + end * u * u * u);
    }
}
