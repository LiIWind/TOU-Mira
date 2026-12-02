using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Roles;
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
        foreach (var dealer in CustomRoleUtils.GetActiveRolesOfType<DealerRole>())
        {
            dealer.BetsThisMeeting = 0;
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
        if (DealerBets.IsOpen(@event.VoteData.Owner.PlayerId))
        {
            @event.AllowSelect = false;
        }
    }

    [RegisterEvent]
    public static void BeforeVoteEventHandler(BeforeVoteEvent @event)
    {
        if (DealerBets.IsOpen(@event.Player.PlayerId))
        {
            @event.Cancel();
        }
    }

    // Dummies try again later when their vote is cancelled here. A vote blocked any later would be lost for good.
    [RegisterEvent]
    public static void DummyVoteEventHandler(DummyVoteEvent @event)
    {
        if (DealerBets.IsOpen(@event.Dummy.myPlayer.PlayerId))
        {
            @event.Cancel();
        }
    }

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
            // Players who voted can no longer be offered a bet.
            if (PlayerControl.LocalPlayer.Data.Role is DealerRole dealer)
            {
                dealer.HideBetButton(voter.PlayerId);
            }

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

        // The meeting waits for the wheel. Whoever has not chosen yet gets a random colour; this check runs again afterwards.
        @event.Cancel();
        DealerBets.HostSpinAllNextFrame();
    }
}
