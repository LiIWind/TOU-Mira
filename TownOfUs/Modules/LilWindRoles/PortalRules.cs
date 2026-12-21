namespace TownOfUs.Modules.LilWindRoles;

internal static class PortalRules
{
    internal readonly record struct Point(float X, float Y)
    {
        public bool Valid => float.IsFinite(X) && float.IsFinite(Y);
        public float DistanceSq(Point p) => (X - p.X) * (X - p.X) + (Y - p.Y) * (Y - p.Y);
    }

    internal enum End : byte { None, A, B }
    internal enum Stage : byte { Empty, OnlyA, Linked, Spent }

    internal struct Contact
    {
        public bool HasSample;
        public Point Previous;
        public bool BlockedUntilExit;
        public float ImmuneUntil;
    }

    internal static bool CanPair(Point a, Point b, float radius) =>
        a.Valid && b.Valid && radius > 0 && float.IsFinite(radius) &&
        a.DistanceSq(b) > 4 * (radius + .1f) * (radius + .1f);

    private static bool Crosses(Point from, Point to, Point center, float r2, float lengthSq)
    {
        if (lengthSq == 0 || from.DistanceSq(center) <= r2) return false;
        if (to.DistanceSq(center) <= r2) return true;
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var t = Math.Clamp(((center.X - from.X) * dx + (center.Y - from.Y) * dy) / lengthSq, 0, 1);
        return new Point(from.X + t * dx, from.Y + t * dy).DistanceSq(center) <= r2;
    }

    internal static End Sample(ref Contact c, Point position, Point a, Point b, float radius, float now, bool eligible)
    {
        if (!eligible || !position.Valid || !CanPair(a, b, radius))
        {
            c.HasSample = false;
            return End.None;
        }

        var from = c.Previous;
        c.Previous = position;
        var step = from.DistanceSq(position);
        var nearest = Math.Min(position.DistanceSq(a), position.DistanceSq(b));
        if (nearest > (radius + .1f) * (radius + .1f)) c.BlockedUntilExit = false;
        if (!c.HasSample || step > 1)
        {
            c.HasSample = true;
            c.BlockedUntilExit |= nearest <= radius * radius;
            return End.None;
        }

        if (c.BlockedUntilExit) return End.None;
        var entered = End.None;
        if (Crosses(from, position, a, radius * radius, step)) entered = End.A;
        else if (Crosses(from, position, b, radius * radius, step)) entered = End.B;
        c.BlockedUntilExit = entered != End.None;
        return now < c.ImmuneUntil ? End.None : entered;
    }

    internal static void Teleported(ref Contact contact) => contact.HasSample = false;

    internal static void AfterWarp(ref Contact c, Point landedAt, float now, float immunity)
    {
        c = new Contact { HasSample = true, Previous = landedAt, BlockedUntilExit = true, ImmuneUntil = now + immunity };
    }

    internal static bool CanPlace(Stage stage, int revision, int expected, byte endpoint, float now, float ready) =>
        revision == expected && (stage is Stage.Empty or Stage.OnlyA) && endpoint == (byte)stage + 1 && now >= ready;

    // Reserve three revisions per pair (empty, A, linked). Even clients that missed
    // both confirmations advance to the same tombstone when the owner dies.
    internal static int ClearedRevision(int revision) => revision - revision % 3 + 3;

    internal static bool IsNewer(int currentRound, int round, int current, int revision, Stage stage) =>
        currentRound == round && revision > current && revision / 3 == current / 3 &&
        revision % 3 == (int)stage && stage is Stage.OnlyA or Stage.Linked;
}
