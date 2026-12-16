namespace TownOfUs.AnimationSystem;

/// <summary>Four sweeps per loop. Each hand passes behind the hips once, on opposite beats.</summary>
internal static class FlossPose
{
    // One swing from the left extreme to the right, in 100 PPU rig space (Y up).
    private readonly record struct Key(float Hip, float Lean, float Lx, float Ly, float Rx, float Ry, float Roll);
    private static readonly Key[] Sweep =
    [
        new( 14, -2, -133,  14, -25, -36, -22),
        new( 13, -2, -123,   5, -17, -40, -17),
        new(  9, -1, -103, -20,   5, -52, -10),
        new(  3,  0,  -76, -51,  42, -70,   2),
        new( -4,  1,  -35, -73,  87, -53,  12),
        new(-10,  2,    6, -55, 119, -22,  22),
        new(-14,  3,   35, -36, 138,   3,  29),
        new(-15,  3,   43, -30, 144,  11,  32),
    ];

    internal static EmotePose Sample(float seconds)
    {
        var phase = (seconds * 30f + .00005f) % 28f;
        var swing = phase % 14f;
        var frame = swing <= 7f ? swing : 14f - swing;
        var i = Math.Min(6, (int)frame);
        var u = frame - i;
        var a = Sweep[i == 0 ? 1 : i - 1];
        var b = Sweep[i];
        var c = Sweep[i + 1];
        var d = Sweep[i == 6 ? 6 : i + 2];
        float Curve(float p, float q, float r, float s) =>
            q + .5f * u * (r - p + u * (2f * p - 5f * q + 4f * r - s + u * (3f * (q - r) + s - p)));

        var hip = Curve(a.Hip, b.Hip, c.Hip, d.Hip) / 100f;
        var lean = -Curve(a.Lean, b.Lean, c.Lean, d.Lean);
        var body = new EmotePart(hip, -.025f * (1f - MathF.Abs(hip) / .15f), lean);

        // Pivot at the hips and solve the length to keep both feet on the floor.
        EmotePart Leg(float side)
        {
            var top = body.Point(side * .38f, -.57f);
            var dx = side * .40f - top.X;
            var dy = top.Y + 1.13f;
            return new EmotePart(top.X, top.Y, MathF.Atan2(dx, dy) * (180f / MathF.PI),
                1f, MathF.Sqrt(dx * dx + dy * dy) / .56f);
        }

        // Change depth only while the fist is clear of the silhouette.
        var leftBehind = phase is > 15f and < 27f;
        var rightBehind = phase is > 7f and < 21f;
        var roll = Curve(a.Roll, b.Roll, c.Roll, d.Roll);
        var reach = Math.Min(1f, seconds * 12f);
        EmotePart Hand(float x, float y, float side, bool behind)
        {
            var centre = side < 0f ? 21f : 14f;
            var depth = behind ? Math.Min(1f, 6f - MathF.Abs(phase - centre)) : 0f;
            // Tuck the rear fist up behind the waist as it crosses the gap between the boots.
            y += depth * Math.Max(0f, -y - 28f) * Math.Clamp((90f - MathF.Abs(x)) / 54f, 0f, 1f);
            var size = (1f - .1f * depth) * (.78f + .22f * reach);
            return new EmotePart(x / 100f, y / 100f, roll - side * 6f, -side * size, size);
        }

        return new EmotePose(body, Leg(-1f), Leg(1f),
            Hand(Curve(a.Lx, b.Lx, c.Lx, d.Lx), Curve(a.Ly, b.Ly, c.Ly, d.Ly), -1f, leftBehind),
            Hand(Curve(a.Rx, b.Rx, c.Rx, d.Rx), Curve(a.Ry, b.Ry, c.Ry, d.Ry), 1f, rightBehind),
            LeftBehind: leftBehind, RightBehind: rightBehind);
    }
}
