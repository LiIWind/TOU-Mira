namespace TownOfUs.Modules.LilWindRoles;

internal sealed record Look(int ColorId, string HatId, string SkinId, string VisorId,
    bool Camouflaged, float ScaleX, float ScaleY, float Alpha);
internal enum ReplayMotion { Idle, Run, ClimbUp, ClimbDown }
internal readonly record struct Pose(byte Id, float X, float Y, bool Visible, bool FlipX, Look? Appearance,
    float BodyOffsetX = 0, float BodyOffsetY = 0, ReplayMotion Motion = ReplayMotion.Idle, bool Teleported = false);
internal readonly record struct Sample(float Time, Pose Pose);
internal readonly record struct DeathMark(float Time, byte VictimId, int LifeId, float X, float Y,
    byte? ApparentAttackerId = null, Pose? Attacker = null);

internal sealed class ChronologistTimeline(float seconds)
{
    private sealed class Track(int capacity)
    {
        private Sample[] data = new Sample[capacity];
        private int head;
        private int count;
        private int Index(int i) => (head + i) % data.Length;

        public void Add(Sample sample, float cutoff)
        {
            while (count > 1 && data[Index(1)].Time <= cutoff)
            {
                head = Index(1);
                count--;
            }
            if (count > 0 && data[Index(count - 1)].Time == sample.Time) count--;
            if (count == data.Length)
            {
                data = Copy(float.MinValue, float.MaxValue);
                Array.Resize(ref data, count * 2);
                head = 0;
            }
            data[Index(count++)] = sample;
        }

        public Sample[] Copy(float start, float end)
        {
            int first = 0, last = count;
            while (last > 0 && data[Index(last - 1)].Time > end) last--;
            while (first + 1 < last && data[Index(first + 1)].Time <= start) first++;
            var result = new Sample[last - first];
            for (var i = first; i < last; i++) result[i - first] = data[Index(i)];
            return result;
        }

        public Pose? Recent(float time)
        {
            for (var i = count - 1; i >= 0; i--)
            {
                var s = data[Index(i)];
                if (s.Time <= time) return s.Pose.Visible && time - s.Time <= .3f ? s.Pose : null;
            }
            return null;
        }
    }

    private readonly Dictionary<byte, Track> tracks = new();
    private readonly Dictionary<(byte, int), DeathMark> deaths = new();
    private float? first;
    private readonly HashSet<byte> teleports = new();

    public void Teleported(byte id) => teleports.Add(id);

    public void Record(float time, Pose pose)
    {
        first ??= time;
        if (!tracks.TryGetValue(pose.Id, out var track))
            tracks[pose.Id] = track = new Track((int)Math.Ceiling(seconds * 10) + 2);
        if (teleports.Remove(pose.Id)) pose = pose with { Teleported = true };
        track.Add(new(time, pose), time - seconds);
        foreach (var pair in deaths)
            if (pair.Value.Time < time - seconds) deaths.Remove(pair.Key);
    }

    public Pose? Recent(byte id, float time) => tracks.GetValueOrDefault(id)?.Recent(time);

    public void MarkDeath(DeathMark mark)
    {
        var key = (mark.VictimId, mark.LifeId);
        if (deaths.TryGetValue(key, out var old))
            mark = old with { ApparentAttackerId = mark.ApparentAttackerId ?? old.ApparentAttackerId };
        if (mark.ApparentAttackerId is byte id && id != mark.VictimId)
            mark = mark with { Attacker = Recent(id, mark.Time) };
        deaths[key] = mark;
    }

    public bool CanReplay(float now, float duration) => now - first >= duration;

    public ReplayClip Freeze(float now, float duration, float x, float y, float radius)
    {
        var start = now - duration;
        var samples = tracks.ToDictionary(t => t.Key, t => t.Value.Copy(start, now));
        return new ReplayClip(start, now, x, y, radius * radius, samples, deaths.Values);
    }

    public void Clear()
    {
        tracks.Clear();
        teleports.Clear();
        deaths.Clear();
        first = null;
    }
}

internal sealed class ReplayClip(float start, float end, float x, float y, float radiusSquared,
    Dictionary<byte, Sample[]> tracks, IEnumerable<DeathMark> marks)
{
    private readonly Dictionary<byte, int> cursors = new();
    private readonly DeathMark[] deaths = marks.Where(m => m.Time >= start && m.Time <= end &&
        Inside(m.X - x, m.Y - y, radiusSquared)).OrderBy(m => m.Time).ToArray();
    private int next;
    public float Start => start;
    public float End => end;
    public float X => x;
    public float Y => y;
    public Dictionary<byte, Sample[]>.KeyCollection Ids => tracks.Keys;
    private static bool Inside(float dx, float dy, float limit) => dx * dx + dy * dy <= limit;
    public bool Contains(float px, float py) => Inside(px - x, py - y, radiusSquared);

    public bool TryNextDeath(float time, out DeathMark mark)
    {
        mark = default;
        if (next >= deaths.Length || deaths[next].Time > time) return false;
        mark = deaths[next++];
        return true;
    }

    public bool TryPoseAt(byte id, float time, out Pose pose)
    {
        pose = default;
        if (time < start || time > end || !tracks.TryGetValue(id, out var path) || path.Length == 0 ||
            time < path[0].Time || time > path[^1].Time) return false;
        var i = cursors.GetValueOrDefault(id);
        while (i + 1 < path.Length && path[i + 1].Time <= time) i++;
        cursors[id] = i;
        var a = path[i];
        pose = a.Pose;
        if (!pose.Visible || pose.Appearance == null) return false;
        if (i + 1 < path.Length)
        {
            var b = path[i + 1];
            float dx = b.Pose.X - pose.X, dy = b.Pose.Y - pose.Y;
            if (b.Pose.Teleported || b.Time - a.Time > .30001f || (b.Pose.Visible && !Inside(dx, dy, 2.25f)))
            {
                if (time - a.Time > .1f) return false;
            }
            else if (b.Pose.Visible)
            {
                var u = (time - a.Time) / (b.Time - a.Time);
                // Use actual displacement between snapshots, even if a remote animator is a frame behind.
                var motion = pose.Motion;
                if (motion is ReplayMotion.Idle or ReplayMotion.Run)
                    motion = dx * dx + dy * dy > .0001f ? ReplayMotion.Run : ReplayMotion.Idle;
                pose = pose with
                {
                    X = pose.X + dx * u, Y = pose.Y + dy * u, Motion = motion,
                    BodyOffsetX = pose.BodyOffsetX + (b.Pose.BodyOffsetX - pose.BodyOffsetX) * u,
                    BodyOffsetY = pose.BodyOffsetY + (b.Pose.BodyOffsetY - pose.BodyOffsetY) * u
                };
            }
        }
        return Contains(pose.X, pose.Y);
    }
}
