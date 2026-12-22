namespace TownOfUs.AnimationSystem;

/// <summary>Hand gestures shared by the front view and the dressed side view.</summary>
internal static class GesturePose
{
    internal static EmotePose SixSeven(float time)
    {
        var pop = Math.Min(1f, time / .15f);
        var wave = MathF.Sin(time * MathF.Tau * 2.2f);
        var bob = MathF.Abs(wave) * .04f;
        var body = new EmotePart(0f, bob);
        EmotePart Hand(float side) => new(side * 1.18f, bob - .27f - side * wave * .25f, wave * 6f, pop, pop);

        return new EmotePose(body, new EmotePart(-.38f, bob - .57f), new EmotePart(.38f, bob - .57f),
            Hand(-1f), Hand(1f));
    }

    internal static EmotePose Neymar(float time, bool side)
    {
        var pop = Math.Min(1f, time / .12f);
        var sway = MathF.Sin(time * MathF.Tau * 1.1f);
        var lean = MathF.Sin(time * MathF.Tau * .9f);
        var body = new EmotePart(0f, MathF.Abs(sway) * .03f, sway * 4f);
        var alternate = (int)(time / .2f) % 2 != 0;

        // Pin each thumb to the head as the fingers tilt and turn towards the camera.
        EmotePart Hand(float x, float direction)
        {
            var angle = body.Angle - direction * (direction * lean * 12f + 6f) + sway * 3f;
            var width = direction * pop * (.85f + .15f * direction * lean);
            return new EmotePart(0f, 0f, angle, width, pop).Pin(.6f, -.16f, body.Point(x, .48f));
        }

        // The side visor is further forward and higher than the front visor.
        var length = pop * (1f + .1f * MathF.Sin(time * MathF.Tau * 2.5f));
        var mouth = body.Point(side ? .33f : -.03f, side ? .13f : -.01f);
        var tongue = new EmotePart(0f, 0f, 0f, pop, length).Pin(0f, .205f, mouth);
        return new EmotePose(body, Foot(body, -.38f), Foot(body, .38f),
            Hand(side ? -.51f : -.55f, 1f), Hand(side ? .76f : .49f, -1f), tongue, alternate, alternate);
    }

    internal static EmotePose Dab(float time)
    {
        // Match the preparation, hit, hold and return of the original 72-tick half-cycle.
        var phase = time % 2.4f;
        var direction = phase < 1.2f ? 1f : -1f;
        var t = phase % 1.2f;
        float Ease(float from, float to)
        {
            var u = Math.Clamp((t - from) / (to - from), 0f, 1f);
            return u * u * (3f - 2f * u);
        }

        var prep = Ease(0f, .12f) - Ease(.12f, .27f);
        var dip = Ease(.15f, .4f) - Ease(.79f, 1.2f);
        var snap = Ease(.21f, .32f) - Ease(.32f, .49f);
        var cover = Ease(.1f, .32f) - Ease(.78f, 1.2f);
        var reach = Ease(.13f, .325f) - Ease(.82f, 1.2f);
        var body = new EmotePart(direction * (.06f * prep - .24f * dip), -.08f * prep - .06f * dip - .04f * snap,
            direction * (14f * dip + 3f * snap - 4f * prep), 1f, 1f - .045f * prep - .02f * snap);
        var visor = body.Point(.26f, .49f);

        EmotePart Hand(float side)
        {
            var extended = side == direction;
            var lift = extended ? reach : cover;
            var x = extended ? direction * 1.04f : visor.X - direction * .15f;
            var y = extended ? .57f + .09f * snap : visor.Y - .12f;
            var rest = side * (.85f + .08f * prep);
            var angle = 46f + 17f * prep + (extended ? 128f : -42f) * lift;
            // Roll the extended palm over as it opens. The outfit itself never flips.
            var open = extended && reach > .5f;
            return new EmotePart(rest + (x - rest) * lift, (-.21f - .16f * prep) * (1f - lift) + y * lift,
                -side * (open ? angle - 180f : angle), open ? side : -side);
        }

        return new EmotePose(body, Foot(body, -.43f), Foot(body, .43f), Hand(-1f), Hand(1f),
            LeftAlternate: direction < 0f && reach > .5f, RightAlternate: direction > 0f && reach > .5f);
    }

    private static EmotePart Foot(EmotePart body, float x)
    {
        var hip = body.Point(MathF.CopySign(.38f, x), -.57f);
        var dx = x - hip.X;
        var dy = hip.Y + 1.13f;
        return new EmotePart(hip.X, hip.Y, MathF.Atan2(dx, dy) * (180f / MathF.PI),
            1f, MathF.Sqrt(dx * dx + dy * dy) / .56f);
    }
}
