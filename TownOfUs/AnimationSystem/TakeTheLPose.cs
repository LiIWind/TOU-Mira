namespace TownOfUs.AnimationSystem;

/// <summary>Two alternating kicks with a rebound between them, facing right before mirroring.</summary>
internal static class TakeTheLPose
{
    // One key every two video frames. Angles are in degrees, offsets in pixels at 100 PPU.
    private readonly record struct Key(float X, float Hop, float Lean, float Back, float Front, float Finger);
    private static readonly Key[] Steps =
    [
        new( 6,  0, -6, -84,  0,   7),
        new( 6,  9, -5, -79,  0,   6),
        new( 4, 21, -4, -59,  0,   5),
        new( 0, 26,  0,   0,  0,   3),
        new(-3, 21,  3,   0, 47,   1),
        new(-5,  8,  5,   0, 76, -13),
        new(-5,  0,  6,   0, 82, -24),
        new(-5,  9,  5,   0, 78, -13),
        new(-3, 21,  3,   0, 49,   3),
        new( 0, 26,  0,   0,  0,   5),
        new( 3, 21, -3, -43,  0,   6),
        new( 5,  9, -5, -75,  0,   7),
    ];

    internal static EmotePose Sample(float seconds)
    {
        var frame = seconds * 15f + .25f;
        var index = (int)frame % Steps.Length;
        var u = frame - MathF.Floor(frame);
        var a = Steps[(index + Steps.Length - 1) % Steps.Length];
        var b = Steps[index];
        var c = Steps[(index + 1) % Steps.Length];
        var d = Steps[(index + 2) % Steps.Length];
        float Curve(float p, float q, float r, float s) =>
            q + .5f * u * (r - p + u * (2f * p - 5f * q + 4f * r - s + u * (3f * (q - r) + s - p)));

        var lean = Curve(a.Lean, b.Lean, c.Lean, d.Lean);
        var body = new EmotePart(Curve(a.X, b.X, c.X, d.X) / 100f,
            (Curve(a.Hop, b.Hop, c.Hop, d.Hop) + .66f * MathF.Abs(lean)) / 100f, lean);
        EmotePart Leg(float side, float kick)
        {
            var hip = body.Point(side * .38f, -.57f);
            var extension = MathF.Abs(kick) / 84f;
            return new EmotePart(hip.X, hip.Y, kick, 1f, 1f + .10f * extension);
        }

        var fist = body.Point(.02f, -.36f);
        var brow = body.Point(.28f, .90f);
        var wrist = Curve(a.Finger, b.Finger, c.Finger, d.Finger);
        var enter = Math.Min(1f, seconds / .1f);
        enter *= enter * (3f - 2f * enter);
        return new EmotePose(body,
            Leg(-1f, Math.Min(0f, Curve(a.Back, b.Back, c.Back, d.Back))),
            Leg(1f, Math.Max(0f, Curve(a.Front, b.Front, c.Front, d.Front))),
            new EmotePart(fist.X, fist.Y, lean),
            new EmotePart(brow.X + .48f * (1f - enter), brow.Y - .46f * (1f - enter),
                wrist - 80f * (1f - enter), .94f, .94f));
    }
}
