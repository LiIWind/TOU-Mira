namespace TownOfUs.Modules.LilWindRoles;

public enum JudgePhase { Defense, Voting, Resolving }

public sealed class JudgeRunoff(byte a, byte b, float defenseSeconds, float votingSeconds)
{
    public byte A => a;
    public byte B => b;
    public JudgePhase Phase { get; private set; } = JudgePhase.Defense;
    public float Remaining { get; private set; } = defenseSeconds;
    public Dictionary<byte, byte> Votes { get; } = new();

    public static bool CanStart(byte judge, byte first, byte second, Func<byte,bool> eligible) =>
        first != second && first != judge && second != judge && first < 252 && second < 252 &&
        eligible(judge) && eligible(first) && eligible(second);

    public void Tick(float seconds) => Remaining = Math.Max(0, Remaining - seconds);

    public void OpenVoting()
    {
        if (Phase != JudgePhase.Defense) return;
        Phase = JudgePhase.Voting;
        Remaining = votingSeconds;
    }

    public bool CanVote(byte voter, byte target, Func<byte,bool> eligible, bool confirmed = false) =>
        Phase == JudgePhase.Voting && (confirmed || Remaining > 0) && (target == A || target == B) &&
        eligible(voter) && !Votes.ContainsKey(voter);

    public bool TryRecordVote(byte voter, byte target, Func<byte,bool> eligible, bool confirmed = false) =>
        CanVote(voter, target, eligible, confirmed) && Votes.TryAdd(voter, target);

    public void RemoveVoter(byte voter) => Votes.Remove(voter);

    public bool ShouldFinish(IEnumerable<byte> voters) =>
        Phase == JudgePhase.Voting && (Remaining <= 0 || voters.All(Votes.ContainsKey));

    public bool Resolve()
    {
        if (Phase == JudgePhase.Resolving) return false;
        Phase = JudgePhase.Resolving;
        return true;
    }

    public (int First, int Second, byte? ExiledId, bool Tie) Tally(Func<byte,bool> eligible)
    {
        int first = 0, second = 0;
        foreach (var vote in Votes)
        {
            if (!eligible(vote.Key)) continue;
            if (vote.Value == A) first++;
            else if (vote.Value == B) second++;
        }
        if (first == second) return (first, second, null, true);
        return (first, second, first > second ? A : B, false);
    }
}
