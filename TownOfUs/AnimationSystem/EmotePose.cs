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
    internal static EmotePose Sample(LilWindEmote emote, float time, bool side = true) => emote switch
    {
        LilWindEmote.SixSeven => GesturePose.SixSeven(time),
        LilWindEmote.Neymar => GesturePose.Neymar(time, side),
        LilWindEmote.Dab => GesturePose.Dab(time),
        LilWindEmote.Floss => FlossPose.Sample(time),
        LilWindEmote.OrangeJustice => OrangeJusticePose.Sample(time),
        LilWindEmote.Griddy => GriddyPose.Sample(time),
        LilWindEmote.TakeTheL => TakeTheLPose.Sample(time),
        _ => throw new ArgumentOutOfRangeException(nameof(emote)),
    };
}
