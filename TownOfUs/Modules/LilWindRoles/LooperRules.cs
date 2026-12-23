namespace TownOfUs.Modules.LilWindRoles;

public readonly record struct LooperSnapshot(float X, float Y, int SaveId);
public readonly record struct LooperTimers(float KillButtonSeconds, float PlayerKillSeconds)
{
    public static LooperTimers Capture(float button, float player) =>
        new(Math.Max(0, button), Math.Max(0, player));
}

public sealed class LooperState(int round, int uses, float readyAt)
{
    public int Round { get; private set; } = round;
    public int Uses { get; private set; } = uses;
    public int Revision { get; private set; }
    public LooperSnapshot? Active { get; private set; }
    public float ExpiresAt { get; private set; }
    public float ReadyAt { get; private set; } = readyAt;
    private float? pausedAt;
    public bool CooldownPaused => pausedAt.HasValue;

    public float Remaining(float now) => Math.Max(0, Active.HasValue
        ? ExpiresAt - now
        : ReadyAt - (pausedAt ?? now));

    public bool SetCooldownPaused(float now, bool pause)
    {
        if (Active.HasValue || pause == CooldownPaused || !float.IsFinite(now)) return false;
        if (pause)
        {
            if (Uses <= 0 || now >= ReadyAt) return false;
            pausedAt = now;
        }
        else
        {
            ReadyAt = now + Remaining(now);
            pausedAt = null;
        }
        return true;
    }

    public void BeginRound(int number, float ready)
    {
        Round = number;
        Active = null;
        pausedAt = null;
        ReadyAt = ready;
        Revision++;
    }

    public bool TrySave(int number, int revision, float now, float duration, float x, float y)
    {
        if (number != Round || revision != Revision || Active != null || Uses <= 0 ||
            CooldownPaused || now < ReadyAt || !float.IsFinite(x) || !float.IsFinite(y)) return false;
        Uses--;
        Active = new(x, y, ++Revision);
        ExpiresAt = now + duration;
        return true;
    }

    public LooperSnapshot? TryReturn(int id, float now, float cooldown) =>
        Active?.SaveId == id && now < ExpiresAt ? Cancel(now, cooldown) : null;

    public LooperSnapshot? ExpireIfDue(float now, float cooldown) =>
        now >= ExpiresAt ? Cancel(ExpiresAt, cooldown) : null;

    public LooperSnapshot? Cancel(float now, float cooldown)
    {
        if (Active is not { } saved) return null;
        Active = null;
        ReadyAt = now + cooldown;
        Revision++;
        return saved;
    }

    public bool ApplyRemote(int number, int revision, int left, LooperSnapshot? active, float deadline,
        float? pausedSince = null)
    {
        if (number != Round || revision <= Revision || !float.IsFinite(deadline) ||
            active is { } s && (!float.IsFinite(s.X) || !float.IsFinite(s.Y))) return false;
        Revision = revision;
        Uses = left;
        Active = active;
        AdjustDeadline(deadline, pausedSince);
        return true;
    }

    public void AdjustDeadline(float deadline, float? pausedSince = null)
    {
        pausedAt = Active.HasValue ? null : pausedSince;
        if (Active.HasValue) ExpiresAt = deadline;
        else ReadyAt = deadline;
    }

    public static bool IsLastAlive(bool eligible, int participants) => eligible && participants == 1;
}
