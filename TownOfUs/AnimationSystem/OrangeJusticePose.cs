namespace TownOfUs.AnimationSystem;

internal static class OrangeJusticePose
{
    // One 35-frame loop at 30 Hz. Coordinates are relative to the resting torso at 100 PPU.
    private readonly record struct Key(float Shift, float Lean, float Lx, float Ly, float La,
        float Rx, float Ry, float Ra, int Hands);

    private static readonly Key[] Keys =
    [
        new(  0,   0, -42, -15,  14,   32, -19, -10, 0),
        new( -6,   3, -97,  -3, -12,   52, -13, -15, 0),
        new(-15,   8,-136, -40,  -6,   80, -58,  36, 1),
        new(-17,   9,-124, -22,  14,   29, -65,  -5, 0),
        new( -9,   5, -79,   7,  39,   22, -35,  12, 0),
        new(  1,  -1, -28,  74,  12,   56,  63,  -5, 0),
        new( 11,  -7, -78,  78,  13,  104,  55,  -9, 1),
        new( 18, -11,-158,  18,  39,  146,  58, -27, 2),
        new( 17, -10,-135,  51, -50,  128,  62,  22, 2),
        new(  3,  -2, -60,  52,  23,   50,  30,  -5, 0),
        new( -9,   6,-104, -12,  20,   39, -33, -14, 0),
        new(-17,  10,-133, -38, -15,   70, -47,  12, 0),
        new(-13,   8,-107, -46, -12,   61, -33, -24, 0),
        new( -4,   3, -45, -32,  28,   51, -19, -24, 1),
        new(  6,  -4,  26, -21,  16,  -10, -31, -15, 0),
        new( 15,  -9,  98, -19,  68,    2, -35,  -7, 0),
        new( 12,  -7,  69, -27,  42,   -5, -43,  -5, 0),
        new(  5,  -2,  14, -20,  12,    3, -32,  -8, 1),
    ];

    internal static EmotePose Sample(float seconds)
    {
        var t = seconds * (30f / 35f) * Keys.Length;
        var index = (int)t % Keys.Length;
        var u = t - (int)t;
        var a = Keys[(index + Keys.Length - 1) % Keys.Length];
        var b = Keys[index];
        var c = Keys[(index + 1) % Keys.Length];
        var d = Keys[(index + 2) % Keys.Length];
        float Curve(float p, float q, float r, float s) =>
            q + .5f * u * (r - p + u * (2f * p - 5f * q + 4f * r - s + u * (3f * (q - r) + s - p)));

        var shift = Curve(a.Shift, b.Shift, c.Shift, d.Shift);
        var lean = Curve(a.Lean, b.Lean, c.Lean, d.Lean);
        var body = new EmotePart(shift * .004f, -.07f * MathF.Abs(lean) / 11f, lean);
        EmotePart Foot(float side)
        {
            var hip = body.Point(side * .38f, -.57f);
            var dx = side * .41f - hip.X;
            var dy = hip.Y + 1.13f;
            return new EmotePart(hip.X, hip.Y, MathF.Atan2(dx, dy) * (180f / MathF.PI),
                1f, MathF.Sqrt(dx * dx + dy * dy) / .56f);
        }

        return new EmotePose(body, Foot(-1f), Foot(1f),
            new EmotePart(Curve(a.Lx, b.Lx, c.Lx, d.Lx) / 100f, Curve(a.Ly, b.Ly, c.Ly, d.Ly) / 100f,
                Curve(a.La, b.La, c.La, d.La)),
            new EmotePart(Curve(a.Rx, b.Rx, c.Rx, d.Rx) / 100f, Curve(a.Ry, b.Ry, c.Ry, d.Ry) / 100f,
                Curve(a.Ra, b.Ra, c.Ra, d.Ra), -1f, 1f),
            Fingers: u < .5f ? b.Hands : c.Hands);
    }
}
