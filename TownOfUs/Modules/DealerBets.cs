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

namespace TownOfUs.Modules;

public enum DealerBetState : byte
{
    Pending,
    Spinning,
    Finished
}

public enum DealerBetOutcome : byte
{
    TargetDies,
    DealerDies,
    Jackpot
}

public sealed class DealerBet(byte dealerId, byte targetId)
{
    public byte DealerId { get; } = dealerId;
    public byte TargetId { get; } = targetId;
    public DealerBetState State { get; set; } = DealerBetState.Pending;
    public DealerColor Choice { get; set; }
    public byte Pocket { get; set; }

    /// <summary>
    /// Gets or sets the time spent in the current state.
    /// </summary>
    public float Elapsed { get; set; }

    public DealerBetOutcome Outcome
    {
        get
        {
            if (DealerWheel.GetColor(Pocket) != Choice)
            {
                return DealerBetOutcome.TargetDies;
            }

            return Choice is DealerColor.Green ? DealerBetOutcome.Jackpot : DealerBetOutcome.DealerDies;
        }
    }
}

/// <summary>
/// Meeting-scoped bets, kept on every client so that a new host can finish them. Only one bet is open at a time.
/// </summary>
public static class DealerBets
{
    /// <summary>
    /// The vote <see cref="TownOfUs.Modifiers.Impostor.BlackmailedModifier"/> casts for its owner. It is cast only once.
    /// </summary>
    public const byte ForcedVoteId = 252;

    // How long the host waits past the target's own timeout before choosing for them (unresponsive client, dummy).
    private const float HostGracePeriod = 3f;

    // A new bet needs this much time to choose a colour before the wheel has to spin.
    private const float MinChoiceTime = 5f;

    // The wheel starts this long before voting time runs out, so a survivor still has a moment to vote.
    private const float VotingEndMargin = DealerWheelOverlay.TotalSeconds + 4f;

    // Coroutines started for an earlier meeting stop once this changes.
    private static int _meetingToken;
    private static bool _spinningAll;

    public static Dictionary<byte, DealerBet> ByTarget { get; } = [];

    /// <summary>
    /// Gets the targets whose forced vote arrived while their bet was open. Kept on every client in case the host changes.
    /// </summary>
    public static HashSet<byte> HeldForcedVotes { get; } = [];

    /// <summary>
    /// Gets or sets the player who hit green. Lasts until the next lobby, because it decides the winner.
    /// </summary>
    public static byte? JackpotWinnerId { get; set; }

    public static bool IsVotingPhase => MeetingHud.Instance &&
                                        MeetingHud.Instance.state is MeetingHud.MeetingStates.NotVoted
                                            or MeetingHud.MeetingStates.Voted;

    public static bool AnyOpen => ByTarget.Values.Any(x => x.State is not DealerBetState.Finished);

    /// <summary>
    /// Whether the player has a bet that is not finished. They cannot vote until it is.
    /// </summary>
    public static bool IsOpen(byte playerId)
    {
        return ByTarget.TryGetValue(playerId, out var bet) && bet.State is not DealerBetState.Finished;
    }

    public static bool CanStartBet()
    {
        return IsVotingPhase && !AnyOpen && GetVotingTimeLeft() > VotingEndMargin + MinChoiceTime;
    }

    /// <summary>
    /// Gets the time the target has to choose, before the host chooses for them.
    /// </summary>
    public static float GetChoiceTime()
    {
        var timeout = OptionGroupSingleton<DealerOptions>.Instance.ChoiceTimeout;
        return Mathf.Max(1f, Mathf.Min(timeout, GetVotingTimeLeft() - VotingEndMargin));
    }

    public static void Clear()
    {
        _meetingToken++;
        _spinningAll = false;
        ByTarget.Clear();
        HeldForcedVotes.Clear();
        DealerBetPrompt.CloseActive();
        DealerWheelOverlay.CloseActive();
    }

    /// <summary>
    /// Forgets everything, including a green win. Not left to the role: a Dealer who died no longer has it in the next lobby.
    /// </summary>
    public static void ResetGame()
    {
        Clear();
        JackpotWinnerId = null;
    }

    public static void Begin(byte dealerId, byte targetId)
    {
        var bet = new DealerBet(dealerId, targetId);
        ByTarget[targetId] = bet;
        Coroutines.Start(CoWatchBet(bet, _meetingToken));
    }

    /// <summary>
    /// Silently drops a bet that is not finished.
    /// </summary>
    public static void Cancel(byte targetId)
    {
        if (!IsOpen(targetId))
        {
            return;
        }

        ByTarget.Remove(targetId);
        DealerWheelOverlay.CloseActive();

        if (PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.PlayerId == targetId)
        {
            DealerBetPrompt.CloseActive();
        }
    }

    public static void CancelAllOpen()
    {
        foreach (var targetId in ByTarget.Keys.Where(IsOpen).ToList())
        {
            Cancel(targetId);
        }
    }

    /// <summary>
    /// Spins the wheel and shows it to everyone. Host only.
    /// </summary>
    public static void HostSpin(PlayerControl target, DealerColor choice)
    {
        if (!AmongUsClient.Instance.AmHost || !IsVotingPhase ||
            !ByTarget.TryGetValue(target.PlayerId, out var bet) || bet.State is not DealerBetState.Pending)
        {
            return;
        }

        if (!IsStillValid(bet))
        {
            Cancel(target.PlayerId);
            HostCastHeldVote(target);
            return;
        }

        var allowed = choice is DealerColor.Red or DealerColor.Black ||
                      (choice is DealerColor.Green && OptionGroupSingleton<DealerOptions>.Instance.GreenBetEnabled);
        if (!allowed)
        {
            choice = DealerWheel.GetRandomChoice();
        }

        DealerRole.RpcSpinWheel(PlayerControl.LocalPlayer, bet.DealerId, target.PlayerId, (byte)choice, DealerWheel.Spin());
    }

    /// <summary>
    /// Applies the result once the wheel has stopped. Host only.
    /// </summary>
    private static void HostFinish(DealerBet bet, PlayerControl target)
    {
        DealerRole.RpcFinishBet(PlayerControl.LocalPlayer, bet.TargetId);

        // Same as a failed guess: whoever loses is their own killer.
        var loser = bet.Outcome switch
        {
            DealerBetOutcome.TargetDies => target,
            DealerBetOutcome.DealerDies => MiscUtils.PlayerById(bet.DealerId),
            _ => null
        };
        if (loser != null && loser && !loser.HasDied())
        {
            loser.RpcMeetingMurder(loser, MeetingAnimation.PlayerNameplateAnimation,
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

        if (target.Data == null || target.Data.Disconnected || target.HasDied() || IsOpen(target.PlayerId) ||
            target.GetVoteData().VotesRemaining <= 0)
        {
            return;
        }

        VotingUtils.RpcCastVote(PlayerControl.LocalPlayer, target.PlayerId, ForcedVoteId);
    }

    /// <summary>
    /// Spins for whoever has not chosen yet on the next frame. The meeting ends once the wheel has stopped. Host only.
    /// </summary>
    public static void HostSpinAllNextFrame()
    {
        if (_spinningAll || ByTarget.Values.All(x => x.State is not DealerBetState.Pending))
        {
            return;
        }

        _spinningAll = true;
        Coroutines.Start(CoSpinAll(_meetingToken));
    }

    private static IEnumerator CoSpinAll(int token)
    {
        yield return null;

        if (token != _meetingToken)
        {
            yield break;
        }

        _spinningAll = false;
        foreach (var bet in ByTarget.Values.Where(x => x.State is DealerBetState.Pending).ToList())
        {
            var target = MiscUtils.PlayerById(bet.TargetId);
            if (target)
            {
                HostSpin(target, DealerWheel.GetRandomChoice());
            }

            // Anything that could not be spun must not keep the meeting open.
            if (bet.State is DealerBetState.Pending)
            {
                Cancel(bet.TargetId);
            }
        }

        if (IsVotingPhase && !AnyOpen)
        {
            MeetingHud.Instance.CheckForEndVoting();
        }
    }

    private static IEnumerator CoWatchBet(DealerBet bet, int token)
    {
        while (true)
        {
            yield return null;

            if (token != _meetingToken || !MeetingHud.Instance || !IsOpen(bet.TargetId))
            {
                yield break;
            }

            var target = MiscUtils.PlayerById(bet.TargetId);
            if (!IsStillValid(bet))
            {
                Cancel(bet.TargetId);
                HostCastHeldVote(target);
                if (AmongUsClient.Instance.AmHost && IsVotingPhase)
                {
                    MeetingHud.Instance.CheckForEndVoting();
                }

                yield break;
            }

            // Checked every frame so that a new host takes over after a migration.
            bet.Elapsed += Time.deltaTime;
            if (!AmongUsClient.Instance.AmHost || !IsVotingPhase)
            {
                continue;
            }

            if (bet.State is DealerBetState.Spinning)
            {
                if (bet.Elapsed >= DealerWheelOverlay.TotalSeconds)
                {
                    HostFinish(bet, target!);
                }
            }
            else if (bet.Elapsed >= OptionGroupSingleton<DealerOptions>.Instance.ChoiceTimeout + HostGracePeriod ||
                     GetVotingTimeLeft() <= VotingEndMargin)
            {
                HostSpin(target!, DealerWheel.GetRandomChoice());
            }
        }
    }

    private static bool IsStillValid(DealerBet bet)
    {
        var target = MiscUtils.PlayerById(bet.TargetId);
        if (target == null || !target || target.Data == null || target.Data.Disconnected || target.HasDied() ||
            target.HasModifier<JailedModifier>())
        {
            return false;
        }

        // Once the wheel spins, the target's fate no longer depends on the Dealer.
        var dealer = MiscUtils.PlayerById(bet.DealerId);
        return bet.State is DealerBetState.Spinning ||
               (dealer != null && dealer && dealer.Data != null && !dealer.Data.Disconnected && !dealer.HasDied());
    }

    private static float GetVotingTimeLeft()
    {
        var options = GameManager.Instance.LogicOptions.TryCast<LogicOptionsNormal>();
        if (options == null || options.GetVotingTime() <= 0)
        {
            return float.MaxValue;
        }

        return options.GetVotingTime() - (MeetingHud.Instance.discussionTimer - options.GetDiscussionTime());
    }
}
