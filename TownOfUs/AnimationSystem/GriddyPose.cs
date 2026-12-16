namespace TownOfUs.AnimationSystem;

/// <summary>One full right-facing stride. Distances in the keys are pixels above the floor at 100 PPU.</summary>
internal static class GriddyPose
{
    private const float Rate = 15f;
    private const float Centre = 113f;
    private const float Ppu = 100f;

    // At the two open poses the leading shoulder, wrist heights and supporting foot differ.
    // Alternate hops bring the fingertips together below the visor. The hands take a different
    // path on the way down, turning palm up before the knuckles roll forward.
    private readonly record struct Key(
        float X, float Hop, float Tilt,
        float NearX, float NearY, float NearRoll, float FarX, float FarY, float FarRoll,
        float LeftX, float LeftY, float RightX, float RightY);

    private static readonly Key[] Stride =
    [
        //  torso       near palm       far palm         near foot   far foot
        new( 3,  1,  4,  -20,  99,   3, 107, 111,   0,  -10,  7,    45, 15),
        new( 5, 16,  6,  -46,  78,   5,  99, 103,  10,  -28, 18,    58, 32),
        new( 7, 29,  7, -115, 114,  18, 143, 143,   7,  -33, 27,    70, 48),
        new( 7, 35,  7, -122, 134,   5, 142, 164,  12,  -36, 28,    70, 51),
        new( 7, 34,  7, -124, 134,   4, 143, 163,  13,  -36, 28,    70, 51),
        new( 6, 18,  7, -126, 118,   8, 140, 143,  10,  -34,  8,    57, 37),
        new( 4,  1,  4, -118,  86,  22, 126, 108,  -4,  -33,  1,    42, 18),
        new( 2, 15,  3,  -57,  78,   0,  87,  99,   8,  -26, 13,    33, 28),
        new( 0, 29,  1,   -2, 119,   2,  91, 129,   3,  -15, 35,    24, 41),
        new( 0, 34,  0,   -9, 167,   0,  93, 171,   0,  -12, 39,    21, 44),
        new( 0, 33,  0,  -10, 167,   0,  94, 171,   0,  -12, 39,    21, 44),
        new(-1, 20, -2,  -21, 143,  -3,  94, 132,  -2,  -12, 24,    27, 32),
        new(-3,  1, -4,  -24, 105,  -5,  98,  95,  -4,  -17,  7,    36, 12),
        new(-4, 13, -5,  -61,  85,  -7,  85,  79,  -7,  -37, 20,    38, 22),
        new(-6, 23, -6, -118, 134,  12, 132, 106, -17,  -50, 23,    49, 27),
        new(-7, 25, -6, -128, 151,  -6, 132, 118,  -4,  -56, 25,    50, 25),
        new(-7, 25, -6, -129, 151,  -7, 133, 118,  -3,  -56, 25,    50, 25),
        new(-4, 14, -5, -129, 139,  -4, 135, 105,  -6,  -45, 12,    42, 20),
        new(-3,  1, -4, -118, 103,  12, 122,  88, -18,  -43,  2,    36, 21),
        new(-2, 15, -3,  -60,  86,  -4,  85,  88,   0,  -28, 20,    29, 34),
        new( 0, 30, -1,    0, 126,   0,  90, 125,   0,  -14, 37,    24, 43),
        new( 0, 34,  0,   -9, 167,   0,  93, 171,   0,  -12, 39,    21, 44),
        new( 0, 33,  0,  -10, 167,   0,  94, 171,   0,  -12, 39,    21, 44),
        new( 1, 20,  2,  -19, 143,   2,  96, 132,   2,  -10, 24,    32, 32),
    ];

    // On entry the palms hang at the sides. Only subsequent strides start in the recoil.
    private static Key At(int frame) => frame switch
    {
        <= 0 => new(0, 0, 0, -89, 61,  0, 73, 72, -10, -38, 0, 38, 10),
        1 => new(3, 9, 3, -96, 74, 11, 99, 85, 0, -36, 9, 52, 18),
        _ => Stride[frame % Stride.Length],
    };

    internal static EmotePose Sample(float seconds)
    {
        var frame = seconds * Rate;
        var index = (int)frame;
        var u = frame - index;
        var a = At(index - 1);
        var b = At(index);
        var c = At(index + 1);
        var d = At(index + 2);

        // Cyclic Catmull-Rom tangents keep the wrists moving through intermediate keys.
        float Curve(float p, float q, float r, float s) =>
            q + .5f * u * (r - p + u * (2f * p - 5f * q + 4f * r - s + u * (3f * (q - r) + s - p)));

        var body = new EmotePart(Curve(a.X, b.X, c.X, d.X) / Ppu, Curve(a.Hop, b.Hop, c.Hop, d.Hop) / Ppu,
            Curve(a.Tilt, b.Tilt, c.Tilt, d.Tilt));

        var left = Curve(a.LeftX, b.LeftX, c.LeftX, d.LeftX);
        var right = Curve(a.RightX, b.RightX, c.RightX, d.RightX);
        // As the knees overlap, close the inner contour while keeping the outer hip attached.
        var inset = .052f * Math.Clamp((70f - (right - left)) / 36f, 0f, 1f);
        EmotePart Boot(float side, float x, float y)
        {
            var hip = body.Point(side * (.38f - inset), -.57f);
            var dx = x / Ppu - hip.X;
            var dy = hip.Y - (y - Centre) / Ppu;
            var angle = MathF.Atan2(dx, dy) * (180f / MathF.PI);
            var length = MathF.Sqrt(dx * dx + dy * dy) / .56f;
            return new EmotePart(hip.X, hip.Y, angle, 1f + inset / .28f, length);
        }

        // Atlas columns: spread, hanging, curled, opening, rings, palm up, knuckles.
        // Keep exact frame boundaries on the same side despite float rounding.
        var phase = (index % 12) + u + .00002f;
        var fingers = frame < 1.5f ? 1 : phase switch
        {
            < .5f => 6,
            < 1.5f => 1,
            < 6.5f => 0,
            < 7.5f => 1,
            < 8.25f => 2,
            < 8.7f => 3,
            < 10.55f => 4,
            < 11.5f => 5,
            _ => 6,
        };
        static EmotePart Hand(float x, float y, float roll) => new(x / Ppu, (y - Centre) / Ppu, roll);

        return new EmotePose(body,
            Boot(-1f, left, Curve(a.LeftY, b.LeftY, c.LeftY, d.LeftY)),
            Boot(1f, right, Curve(a.RightY, b.RightY, c.RightY, d.RightY)),
            Hand(Curve(a.NearX, b.NearX, c.NearX, d.NearX), Curve(a.NearY, b.NearY, c.NearY, d.NearY),
                Curve(a.NearRoll, b.NearRoll, c.NearRoll, d.NearRoll)),
            Hand(Curve(a.FarX, b.FarX, c.FarX, d.FarX), Curve(a.FarY, b.FarY, c.FarY, d.FarY),
                Curve(a.FarRoll, b.FarRoll, c.FarRoll, d.FarRoll)), Fingers: fingers);
    }
}
