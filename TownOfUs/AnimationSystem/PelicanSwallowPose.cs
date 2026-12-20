namespace TownOfUs.AnimationSystem;

// Normalized time in the player's local plane. +X faces the target, +Y points down.
// The origin is at mid-height, and one unit is one standing player.
internal readonly struct PelicanSwallowPose
{
    internal const int FrameCount = 8;
    internal const float Duration = .5f;
    internal readonly float Open, Fold, Turn, Eaten, Gulp, Throat, X, Y, Scale, Face;
    private readonly float _across, _down, _length, _arch, _rest;

    internal PelicanSwallowPose(float time, float x, float y, float size)
    {
        float Ease(float from, float to)
        {
            var t = Math.Clamp((time - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        Face = x < 0 ? -1 : 1;
        x = Math.Abs(x);
        var distance = MathF.Sqrt(x * x + y * y);
        _across = distance < .001f ? 1f : x / distance;
        _down = distance < .001f ? 0f : y / distance;
        _length = Math.Min(1.43f, distance);
        _arch = Math.Clamp(.41f * _length, .16f, .56f) * (1f - .29f * _down * _down);
        Open = Ease(.02f, .255f) * (1f - Ease(.455f, .605f));
        Fold = Ease(.115f, .55f) * (1f - Ease(.615f, .97f));
        var angle = Math.Min(2.19f, MathF.PI * .5f + MathF.Atan2(_down, _across));
        Turn = angle * Ease(.185f, .535f) * (1f - Ease(.63f, .93f));
        _rest = (.144f + .11f * Open) * (1f - Fold) * (1f - Fold);

        Eaten = Ease(.39f, .575f);
        var pull = Ease(.32f, .56f);
        X = x + (_length * _across - x) * pull;
        Y = y + (_length * _down - y) * pull;
        Scale = size * (1f - .94f * Eaten);
        Gulp = Ease(.55f, .655f) * (1f - Ease(.745f, .925f));
        Throat = .90f - .62f * Ease(.575f, .91f);
    }

    internal (float X, float Y) Spine(float u)
    {
        // Reveal a single arch from the hips and roll it back along the same curve.
        var s = u * Fold;
        var along = _length * s * (.38f + .62f * s * (3f - 2f * s));
        var up = 4f * _arch * s * (1f - s);
        return (along * _across + up * _down, -.036f + .091f * s + along * _down - up * _across - _rest * u);
    }
}
