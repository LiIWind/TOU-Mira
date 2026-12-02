using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Voting;
using TownOfUs.Events.Misc;
using TownOfUs.Events.Modifiers;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Events.Neutral;

public static class DealerEvents
{
    private static readonly List<CustomVote> VotesBeforeBlock = [];
    private static int _votesRemainingBeforeBlock;

    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent _)
    {
        ResetMeeting();
    }

    [RegisterEvent]
    public static void EndMeetingEventHandler(EndMeetingEvent _)
    {
        ResetMeeting();
    }

    private static void ResetMeeting()
    {
        DealerBets.Clear();
        foreach (var dealer in CustomRoleUtils.GetActiveRolesOfType<DealerRole>())
        {
            dealer.BetsThisMeeting = 0;
        }
    }

    [RegisterEvent]
    public static void VotingCompleteEventHandler(VotingCompleteEvent _)
    {
        DealerBets.CancelAllPending();
    }

    [RegisterEvent]
    public static void PlayerDeathEventHandler(PlayerDeathEvent @event)
    {
        DealerBets.Cancel(@event.Player.PlayerId);
    }

    [RegisterEvent]
    public static void PlayerLeaveEventHandler(PlayerLeaveEvent @event)
    {
        var player = @event.ClientData?.Character;
        if (player != null)
        {
            DealerBets.Cancel(player.PlayerId);
        }
    }

    [RegisterEvent]
    public static void MeetingSelectEventHandler(MeetingSelectEvent @event)
    {
        if (DealerBets.IsVoteBlocked(@event.VoteData.Owner.PlayerId))
        {
            @event.AllowSelect = false;
        }
    }

    [RegisterEvent]
    public static void BeforeVoteEventHandler(BeforeVoteEvent @event)
    {
        if (DealerBets.IsVoteBlocked(@event.Player.PlayerId))
        {
            @event.Cancel();
        }
    }

    // Dummies try again later when their vote is cancelled here. A vote blocked any later would be lost for good.
    [RegisterEvent]
    public static void DummyVoteEventHandler(DummyVoteEvent @event)
    {
        if (DealerBets.IsPending(@event.Dummy.myPlayer.PlayerId))
        {
            @event.Cancel();
        }
    }

    // Cancelling does not stop the other handlers (Mayor, Knighted), which add votes by themselves.
    // The state from before them is stored here and put back once they are done.
    [RegisterEvent(-1000)]
    public static void HandleVoteEventFirst(HandleVoteEvent @event)
    {
        if (!DealerBets.IsVoteBlocked(@event.VoteData.Owner.PlayerId))
        {
            return;
        }

        VotesBeforeBlock.Clear();
        VotesBeforeBlock.AddRange(@event.VoteData.Votes);
        _votesRemainingBeforeBlock = @event.VoteData.VotesRemaining;
        @event.Cancel();
        @event.PreventVote = true;
    }

    [RegisterEvent(1000)]
    public static void HandleVoteEventLast(HandleVoteEvent @event)
    {
        var voter = @event.VoteData.Owner;
        if (!DealerBets.IsVoteBlocked(voter.PlayerId))
        {
            // Players who voted can no longer be offered a bet.
            if (PlayerControl.LocalPlayer.Data.Role is DealerRole dealer)
            {
                dealer.HideBetButton(voter.PlayerId);
            }

            return;
        }

        // A Blackmailed player's only vote: the host casts it again once the bet is over.
        if (@event.TargetId == DealerBets.ForcedVoteId && DealerBets.IsPending(voter.PlayerId))
        {
            DealerBets.HeldForcedVotes.Add(voter.PlayerId);
        }

        @event.VoteData.Votes.Clear();
        @event.VoteData.Votes.AddRange(VotesBeforeBlock);
        @event.VoteData.SetRemainingVotes(_votesRemainingBeforeBlock);
        VotesBeforeBlock.Clear();
        @event.Cancel();
        @event.PreventVote = true;
        DealerRole.RevokeProsecution(voter);
    }

    [RegisterEvent(-100)]
    public static void CheckForEndVotingEventHandler(CheckForEndVotingEvent @event)
    {
        if (!@event.IsVotingComplete || !AmongUsClient.Instance.AmHost || !DealerBets.IsVotingPhase ||
            !DealerBets.ByTarget.Keys.Any(DealerBets.IsPending))
        {
            return;
        }

        // Resolving can kill the target, which checks for the end of voting again, so it has to wait for this check.
        @event.Cancel();
        DealerBets.HostResolveAllNextFrame();
    }

    // After Knighted and Tiebreaker (0) and Swapper (10), but before anything that prevents the ejection (30).
    [RegisterEvent(20)]
    public static void DoubleVoteHandler(ProcessVotesEvent @event)
    {
        if (@event.OverruledVote || CustomRoleUtils.GetActiveRolesOfType<ProsecutorRole>()
                .Any(x => !x.Player.HasDied() && x.HasProsecuted && x.ProsecuteVictim != byte.MaxValue))
        {
            return;
        }

        var votes = @event.Votes.ToList();
        var bonusVotes = new List<CustomVote>();
        foreach (var (targetId, state) in DealerBets.ByTarget)
        {
            if (state is not DealerBetState.WonDouble)
            {
                continue;
            }

            // Exactly one extra vote, no matter how many the target already has. A Blackmailed player's forced vote is
            // not a vote for anyone, so it is never doubled.
            var index = votes.FindIndex(x => x.Voter == targetId && x.Suspect != DealerBets.ForcedVoteId);
            if (index >= 0)
            {
                bonusVotes.Add(votes[index]);
            }
        }

        if (bonusVotes.Count == 0)
        {
            return;
        }

        votes.AddRange(bonusVotes);

        // The event's list is what every client displays, so a bonus vote only goes there if the outcome is public.
        // The Swapper has already moved these votes, and moves them back for display like any other vote.
        if (OptionGroupSingleton<DealerOptions>.Instance.AnnounceBetResults)
        {
            @event.Votes.AddRange(bonusVotes);
        }

        var swapper = CustomRoleUtils.GetActiveRolesOfType<SwapperRole>()
            .FirstOrDefault(x => !x.Player.HasDied() && x.Swap1 && x.Swap2);

        // Hidden Knighted votes are not part of the event's list, so the Swapper has not moved them yet.
        votes.AddRange(KnightedEvents.ExtraKnightVotes.Select(x =>
            swapper == null ? x : new CustomVote(x.Voter, GetSwapped(x.Suspect, swapper))));

        var exiled = VotingUtils.GetExiled(votes, out var isTie);

        // The Swapper already adds the tiebreaking vote to the event's list.
        if (isTie && swapper == null && TiebreakerEvents.TiebreakingVote.HasValue)
        {
            votes.Add(TiebreakerEvents.TiebreakingVote.Value);
            exiled = VotingUtils.GetExiled(votes, out _);
        }

        // Once the list has changed, MiraAPI recounts it without the hidden votes, unless the exiled player was modified.
        // Setting the same value again does not count as a modification, so another one is set first.
        if (!@event.ExiledPlayerModified && @event.ExiledPlayer == exiled)
        {
            @event.ExiledPlayer = exiled == null ? PlayerControl.LocalPlayer.Data : null;
        }

        @event.ExiledPlayer = exiled;
    }

    private static byte GetSwapped(byte suspect, SwapperRole swapper)
    {
        if (suspect == swapper.Swap1.PlayerId)
        {
            return swapper.Swap2.PlayerId;
        }

        return suspect == swapper.Swap2.PlayerId ? swapper.Swap1.PlayerId : suspect;
    }

    [RegisterEvent(30)]
    public static void ImmunityHandler(ProcessVotesEvent @event)
    {
        if (@event.ExiledPlayer != null &&
            DealerBets.ByTarget.TryGetValue(@event.ExiledPlayer.PlayerId, out var state) &&
            state is DealerBetState.WonImmunity)
        {
            @event.ExiledPlayer = null;
        }
    }
}
