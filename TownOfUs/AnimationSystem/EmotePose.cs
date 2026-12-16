using System.Numerics;
using TownOfUs.Modules;

namespace TownOfUs.AnimationSystem;

/// <summary>Transform in the local space of the emote (100 pixels per unit, Y up).</summary>
internal readonly record struct EmotePart(float X, float Y, float Angle = 0f, float Width = 1f, float Height = 1f)
{
    internal Vector2 Point(float x, float y)
    {
        var radians = Angle * (MathF.PI / 180f);
        var sin = MathF.Sin(radians);
        var cos = MathF.Cos(radians);
        return new Vector2(X + x * Width * cos - y * Height * sin, Y + x * Width * sin + y * Height * cos);
    }

    internal EmotePart Pin(float x, float y, Vector2 target)
    {
        var delta = target - Point(x, y);
        return this with { X = X + delta.X, Y = Y + delta.Y };
    }
}

/// <summary>One frame of the dance, independent of Unity and the frame rate.</summary>
internal readonly record struct EmotePose(
    EmotePart Body, EmotePart LeftLeg, EmotePart RightLeg, EmotePart LeftHand, EmotePart RightHand,
    EmotePart Tongue = default, bool LeftAlternate = false, bool RightAlternate = false, int Fingers = 0)
{
    private const float Tau = 2f * MathF.PI;
    private const float HipY = -.64f;

    internal static EmotePose Sample(LilWindEmote emote, float time) => emote switch
    {
        LilWindEmote.Griddy => GriddyPose.Sample(time),
        LilWindEmote.TakeTheL => TakeTheL(time),
        LilWindEmote.Neymar => Neymar(time),
        LilWindEmote.Dab => Dab(time),
        _ => SixSeven(time),
    };

    private static float Ease(float from, float to, float t)
    {
        var u = Math.Clamp((t - from) / (to - from), 0f, 1f);
        return u * u * (3f - 2f * u);
    }

    private static float Pulse(float start, float peak, float end, float t) =>
        Ease(start, peak, t) - Ease(peak, end, t);

    private static float Enter(float t) => Ease(0f, .14f, t) + .09f * Pulse(.07f, .14f, .23f, t);

    // Tilt and compress the chest around the hips so the supporting foot stays on the floor.
    private static EmotePart Chest(float angle, float squash, float hop = 0f, float shift = 0f) =>
        new EmotePart(0f, 0f, angle, 1f + .5f * squash, 1f - squash)
            .Pin(0f, HipY, new Vector2(shift, HipY + hop));

    // The leg sprites continue behind the torso. Swing each one from its own hip.
    private static EmotePart Leg(float side, float kick, float lift, float hop, float shift, float length = 1f)
    {
        var hip = side < 0f ? -.38f : .36f;
        return new EmotePart(0f, 0f, side * kick, 1f, length)
            .Pin(hip, HipY, new Vector2(hip + shift, HipY + hop + lift));
    }

    private static EmotePose SixSeven(float t)
    {
        // Elbows lead the palms. Reverse the wrists slightly after the change of direction.
        var beat = Tau * t / .60f;
        var wave = MathF.Sin(beat);
        var weight = MathF.Sin(beat - .38f);
        var pop = Enter(t);
        var body = Chest(5.5f * weight, .052f * MathF.Cos(beat * 2f - .5f));
        EmotePart Palm(float side)
        {
            var rise = -side * wave;
            var x = side * (1.04f + .15f * MathF.Cos(beat) * side + .06f * rise);
            var y = -.07f + .46f * rise - .34f * (1f - pop);
            var size = pop * (.91f + .08f * rise);
            return new EmotePart(x, y, 13f * MathF.Sin(beat - .75f) - side * 4f, size, size);
        }

        return new EmotePose(body, new(0, 0), new(0, 0), Palm(-1f), Palm(1f));
    }

    private static EmotePose TakeTheL(float t)
    {
        var beat = t / .38f;
        var step = (int)beat;
        var u = beat - step;
        var side = step % 2 == 0 ? -1f : 1f;
        var crouch = Pulse(0f, .12f, .28f, u) + .7f * Pulse(.74f, .85f, 1f, u);
        var kick = Ease(.12f, .45f, u) - Ease(.56f, .92f, u);
        var air = Math.Clamp((u - .14f) / .64f, 0f, 1f);
        var hop = .16f * 4f * air * (1f - air);
        var shift = -side * .085f * kick;
        var body = Chest(side * 10f * kick, .09f * crouch - .038f * kick, hop, shift);

        // Hit the L above the visor while the other hand swings back across the hip.
        var pop = Enter(t);
        var brow = body.Point(-.53f, .82f - .23f * (1f - pop));
        var left = new EmotePart(brow.X, brow.Y, body.Angle + side * 5f * kick, .81f * pop, .81f * pop);
        var pump = side * Pulse(.13f, .55f, .98f, u);
        var right = new EmotePart(.74f - .37f * pump, -.24f + hop + .095f * pump,
            113f + 36f * pump, .66f * pop, .66f * pop);
        EmotePart Foot(float s) => s == side
            ? Leg(s, 53f * kick, .116f * kick, hop, shift, 1f + .26f * kick)
            : Leg(s, -7f * kick, 0f, hop, shift);
        return new EmotePose(body, Foot(-1f), Foot(1f), left, right);
    }

    private static EmotePose Neymar(float t)
    {
        var phase = Tau * t / .92f;
        var sway = MathF.Sin(phase);
        var body = Chest(8f * sway, .047f * MathF.Cos(2f * phase - .4f));
        var pop = Enter(t);
        var wiggle = MathF.Sin(phase * 3f - .42f);

        // Both drawings have different thumb tips. Keep each planted on the moving head.
        EmotePart Hand(float s, bool curled)
        {
            var ear = body.Point(-.03f + .52f * s, .48f);
            var tilt = body.Angle + 8f * s + 14f * wiggle;
            var width = -.88f * s * pop * (1f + .11f * s * wiggle);
            return new EmotePart(0f, 0f, tilt, width, .92f * pop)
                .Pin(curled ? .57f : .60f, -.16f, ear);
        }

        // The tongue trails the head, with its top edge fixed below the visor.
        var outTime = Enter(t - .065f);
        var stretch = 1.09f + .16f * MathF.Sin(2f * phase - 1f);
        var tongue = new EmotePart(0f, 0f, -13f * MathF.Sin(phase - .68f), outTime, outTime * stretch)
            .Pin(0f, .205f, body.Point(-.03f, -.01f));
        var curled = wiggle > 0f;
        return new EmotePose(body, new(0, 0), new(0, 0), Hand(-1f, curled), Hand(1f, !curled),
            tongue, curled, !curled);
    }

    private static EmotePose Dab(float t)
    {
        // Wind up, hit the diagonal, recoil, then open the arms before reversing the pose.
        var beat = t / 1.2f;
        var side = (int)beat % 2 == 0 ? 1f : -1f;
        var u = beat % 1f;
        var wind = Pulse(0f, .10f, .22f, u);
        var hit = Ease(.10f, .255f, u) - Ease(.73f, 1f, u);
        var snap = Pulse(.17f, .255f, .41f, u);
        var settle = Pulse(.32f, .49f, .73f, u);
        var tilt = side * (15f * hit + 3f * snap - 5f * wind - 1.5f * settle);
        var body = Chest(tilt, .062f * wind + .068f * snap + .035f * hit - .03f * settle);
        var pop = Enter(t);
        EmotePart Arm(float s)
        {
            var extended = s == side;
            var reach = extended ? hit + .09f * snap : hit;
            var x = s * (.86f + (extended ? .045f : -.25f) * reach - .10f * wind);
            var y = -.27f + (extended ? .94f : .52f) * reach - .14f * wind + .11f * settle;
            var angle = side * (30f * hit + 4f * snap - 90f * (1f - hit)) + s * 23f * (1f - hit);
            var width = .54f + (extended ? .49f : .17f) * reach;
            return new EmotePart(x, y, angle, side * width * pop, pop);
        }

        return new EmotePose(body, Leg(-1f, 13f * hit, 0f, 0f, 0f), Leg(1f, 13f * hit, 0f, 0f, 0f),
            Arm(-1f), Arm(1f));
    }
}
