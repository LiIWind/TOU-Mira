using System.Collections;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using MiraAPI.Voting;
using Reactor.Utilities;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules.Components;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules;

public enum DealerBetKind : byte
{
    Normal,
    AllIn
}

public enum DealerBetState : byte
{
    Pending,
    WonDouble,
    LostVote,
    WonImmunity,
    LostLife
}

/// <summary>
/// Meeting-scoped bet state, kept on every client. Only the host's copy decides the outcome of the vote.
/// </summary>
public static class DealerBets
{
    /// <summary>
    /// The vote <see cref="TownOfUs.Modifiers.Impostor.BlackmailedModifier"/> casts for its owner. It is cast only once.
    /// </summary>
    public const byte ForcedVoteId = 252;

    // How long the host waits past the target's own timeout before choosing for them (unresponsive client, dummy).
    private const float HostGracePeriod = 3f;

    // Pending bets are resolved this long before voting time runs out, so they never outlive the vote.
    private const float VotingEndMargin = 1.5f;

    // Coroutines started for an earlier meeting stop once this changes.
    private static int _meetingToken;
    private static bool _resolvingAll;

    public static Dictionary<byte, DealerBetState> ByTarget { get; } = [];

    /// <summary>
    /// Gets the id of the Dealer who made the bet, by target id.
    /// </summary>
    public static Dictionary<byte, byte> DealerByTarget { get; } = [];

    /// <summary>
    /// Gets the targets whose forced vote arrived while their bet was pending. Kept on every client in case the host changes.
    /// </summary>
    public static HashSet<byte> HeldForcedVotes { get; } = [];

    public static bool IsVotingPhase => MeetingHud.Instance &&
                                        MeetingHud.Instance.state is MeetingHud.MeetingStates.NotVoted
                                            or MeetingHud.MeetingStates.Voted;

    public static bool IsPending(byte playerId)
    {
        return ByTarget.TryGetValue(playerId, out var state) && state is DealerBetState.Pending;
    }

    public static bool IsVoteBlocked(byte playerId)
    {
        return ByTarget.TryGetValue(playerId, out var state) &&
               state is DealerBetState.Pending or DealerBetState.LostVote;
    }

    public static void Clear()
    {
        _meetingToken++;
        _resolvingAll = false;
        ByTarget.Clear();
        DealerByTarget.Clear();
        HeldForcedVotes.Clear();
        DealerBetPrompt.CloseActive();
    }

    public static void Begin(byte dealerId, byte targetId)
    {
        ByTarget[targetId] = DealerBetState.Pending;
        DealerByTarget[targetId] = dealerId;
        Coroutines.Start(CoWatchBet(targetId, _meetingToken));
    }

    /// <summary>
    /// Silently drops a bet that has not been resolved yet.
    /// </summary>
    public static void Cancel(byte targetId)
    {
        if (!IsPending(targetId))
        {
            return;
        }

        ByTarget.Remove(targetId);
        DealerByTarget.Remove(targetId);

        if (PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.PlayerId == targetId)
        {
            DealerBetPrompt.CloseActive();
        }
    }

    public static void CancelAllPending()
    {
        foreach (var targetId in ByTarget.Keys.Where(IsPending).ToList())
        {
            Cancel(targetId);
        }
    }

    public static DealerBetKind GetRandomKind()
    {
        return OptionGroupSingleton<DealerOptions>.Instance.AllInOptionEnabled && Random.value < 0.5f
            ? DealerBetKind.AllIn
            : DealerBetKind.Normal;
    }

    /// <summary>
    /// Flips the coin and sends the outcome to everyone. Host only.
    /// </summary>
    public static void HostResolve(PlayerControl target, DealerBetKind kind)
    {
        if (!AmongUsClient.Instance.AmHost || !IsVotingPhase || !IsPending(target.PlayerId))
        {
            return;
        }

        if (!IsStillBettable(target))
        {
            Cancel(target.PlayerId);
            HostCastHeldVote(target);
            return;
        }

        var options = OptionGroupSingleton<DealerOptions>.Instance;
        var won = Random.value < options.CoinWinChance / 100f;

        DealerBetState state;
        if (kind is DealerBetKind.AllIn && options.AllInOptionEnabled)
        {
            state = won ? DealerBetState.WonImmunity : DealerBetState.LostLife;
        }
        else
        {
            state = won ? DealerBetState.WonDouble : DealerBetState.LostVote;
        }

        DealerRole.RpcResolveBet(PlayerControl.LocalPlayer, target.PlayerId, (byte)state);

        if (state is DealerBetState.LostLife)
        {
            // Same as a failed guess: the target is their own killer, the Dealer gets no kill.
            target.RpcMeetingMurder(target, MeetingAnimation.PlayerNameplateAnimation,
                CustomTouMurderRpcs.GetRandomMeetingAnim(DeathAnimType.Nameplate), causeOfDeath: "DealerBet");
        }

        HostCastHeldVote(target);

        // The bet may have been the last thing the meeting was waiting for.
        if (IsVotingPhase)
        {
            MeetingHud.Instance.CheckForEndVoting();
        }
    }

    /// <summary>
    /// Casts the forced vote that was held back during the bet. The player cannot vote by hand, so the meeting
    /// would otherwise wait for them forever. Host only.
    /// </summary>
    private static void HostCastHeldVote(PlayerControl? target)
    {
        if (!AmongUsClient.Instance.AmHost || !IsVotingPhase || target == null || !target ||
            !HeldForcedVotes.Remove(target.PlayerId))
        {
            return;
        }

        if (target.Data == null || target.Data.Disconnected || target.HasDied() || IsVoteBlocked(target.PlayerId) ||
            target.GetVoteData().VotesRemaining <= 0)
        {
            return;
        }

        VotingUtils.RpcCastVote(PlayerControl.LocalPlayer, target.PlayerId, ForcedVoteId);
    }

    /// <summary>
    /// Resolves every open bet with a random choice on the next frame, then lets the meeting end. Host only.
    /// </summary>
    public static void HostResolveAllNextFrame()
    {
        if (_resolvingAll)
        {
            return;
        }

        _resolvingAll = true;
        Coroutines.Start(CoResolveAll(_meetingToken));
    }

    private static IEnumerator CoResolveAll(int token)
    {
        yield return null;

        if (token != _meetingToken)
        {
            yield break;
        }

        _resolvingAll = false;
        foreach (var targetId in ByTarget.Keys.Where(IsPending).ToList())
        {
            var target = MiscUtils.PlayerById(targetId);
            if (target)
            {
                HostResolve(target, GetRandomKind());
            }

            // Anything that could not be resolved must not keep the meeting open.
            Cancel(targetId);
        }

        if (IsVotingPhase)
        {
            MeetingHud.Instance.CheckForEndVoting();
        }
    }

    private static IEnumerator CoWatchBet(byte targetId, int token)
    {
        var elapsed = 0f;
        while (true)
        {
            yield return null;

            if (token != _meetingToken || !MeetingHud.Instance || !IsPending(targetId))
            {
                yield break;
            }

            var target = MiscUtils.PlayerById(targetId);
            if (!IsStillBettable(target))
            {
                Cancel(targetId);
                HostCastHeldVote(target);
                yield break;
            }

            // Checked every frame so that a new host takes over after a migration.
            elapsed += Time.deltaTime;
            if (AmongUsClient.Instance.AmHost && IsVotingPhase &&
                (elapsed >= OptionGroupSingleton<DealerOptions>.Instance.ChoiceTimeout + HostGracePeriod ||
                 IsVotingAboutToEnd()))
            {
                HostResolve(target, GetRandomKind());
                yield break;
            }
        }
    }

    private static bool IsStillBettable(PlayerControl? target)
    {
        return target != null && target.Data != null && !target.Data.Disconnected && !target.HasDied() &&
               !target.HasModifier<JailedModifier>();
    }

    private static bool IsVotingAboutToEnd()
    {
        var options = GameManager.Instance.LogicOptions.TryCast<LogicOptionsNormal>();
        if (options == null || options.GetVotingTime() <= 0)
        {
            return false;
        }

        return MeetingHud.Instance.discussionTimer - options.GetDiscussionTime() >=
               options.GetVotingTime() - VotingEndMargin;
    }
}
