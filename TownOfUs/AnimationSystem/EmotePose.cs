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
    EmotePart Tongue = default, bool LeftAlternate = false, bool RightAlternate = false, int Fingers = 0, bool LeftBehind = false, bool RightBehind = false)
{
    private const float Tau = 2f * MathF.PI;
    private const float HipY = -.64f;

    internal static EmotePose Sample(LilWindEmote emote, float time) => emote switch
    {
        LilWindEmote.Floss => FlossPose.Sample(time),
        LilWindEmote.OrangeJustice => OrangeJusticePose.Sample(time),
        LilWindEmote.Griddy => GriddyPose.Sample(time),
        LilWindEmote.TakeTheL => TakeTheLPose.Sample(time),
        LilWindEmote.Dab => Dab(time),
        _ => throw new ArgumentOutOfRangeException(nameof(emote)),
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
