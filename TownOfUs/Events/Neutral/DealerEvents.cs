using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Voting;
using TownOfUs.Modules;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Events.Neutral;

public static class DealerEvents
{
    private static readonly List<CustomVote> VotesBeforeBlock = [];
    private static int _votesRemainingBeforeBlock;

    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            DealerBets.ResetGame();
        }
    }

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
        // A departing player may still be listed after its network data was removed.
        foreach (var player in PlayerControl.AllPlayerControls.ToArray())
        {
            if (player && player.Data && player.Data.Role is DealerRole dealer)
            {
                dealer.BetsThisMeeting = 0;
            }
        }
    }

    [RegisterEvent]
    public static void VotingCompleteEventHandler(VotingCompleteEvent _)
    {
        DealerBets.CancelAllOpen();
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
        if (DealerBets.IsVoteBlocked(@event.Dummy.myPlayer.PlayerId))
        {
            @event.Cancel();
        }
    }

    // Only for the target. Votes of others that were already on their way when the wheel started still count, or the
    // host and the voter would disagree about them.
    // Cancelling does not stop the other handlers (Mayor, Knighted), which add votes by themselves.
    // The state from before them is stored here and put back once they are done.
    [RegisterEvent(-1000)]
    public static void HandleVoteEventFirst(HandleVoteEvent @event)
    {
        if (!DealerBets.IsOpen(@event.VoteData.Owner.PlayerId))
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
        if (!DealerBets.IsOpen(voter.PlayerId))
        {
            return;
        }

        // A Blackmailed player's only vote: the host casts it again once the bet is over.
        if (@event.TargetId == DealerBets.ForcedVoteId)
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
            !DealerBets.AnyOpen)
        {
            return;
        }

        // The meeting waits for the bet, even if everyone has voted. This check runs again once the bet is over.
        @event.Cancel();
    }
}
