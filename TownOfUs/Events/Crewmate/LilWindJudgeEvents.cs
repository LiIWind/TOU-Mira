using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Events.Vanilla.Player;
using TownOfUs.Modules;

namespace TownOfUs.Events.Crewmate;

public static class LilWindJudgeEvents
{
    [RegisterEvent]
    public static void Round(RoundStartEvent e)
    {
        if (!e.TriggeredByIntro) return;
        JudgeMeeting.Clear();
        JudgeMeeting.UsedThisGame = false;
    }

    [RegisterEvent]
    public static void Start(StartMeetingEvent e) => JudgeMeeting.Start(e.MeetingHud);

    [RegisterEvent]
    public static void End(EndMeetingEvent e) => JudgeMeeting.Clear();

    [RegisterEvent]
    public static void Death(PlayerDeathEvent e) => JudgeMeeting.Prune();

    [RegisterEvent]
    public static void Leave(PlayerLeaveEvent e) => JudgeMeeting.Prune();

    [RegisterEvent]
    public static void Complete(VotingCompleteEvent e) => JudgeMeeting.Complete();

    [RegisterEvent]
    public static void Select(MeetingSelectEvent e)
    {
        if (JudgeMeeting.ControlsVoting) e.AllowSelect &= JudgeMeeting.CanVote(e.TargetId);
    }

    [RegisterEvent(-2000)]
    public static void Before(BeforeVoteEvent e)
    {
        if (!JudgeMeeting.ControlsVoting) return;
        e.Cancel();
        JudgeMeeting.Vote(e.VoteArea);
    }

    [RegisterEvent(-2000)]
    public static void Handle(HandleVoteEvent e)
    {
        if (!JudgeMeeting.ControlsVoting) return;
        e.Cancel();
        e.PreventVote = true;
    }

    [RegisterEvent(-2000)]
    public static void Check(CheckForEndVotingEvent e)
    {
        if (JudgeMeeting.ControlsVoting) e.Cancel();
    }

    [RegisterEvent]
    public static void Dummy(DummyVoteEvent e)
    {
        if (JudgeMeeting.Runoff is not { } r) return;
        e.Cancel();
        JudgeMeeting.ValidateVote(e.Dummy.myPlayer.PlayerId, UnityEngine.Random.value < 0.5f ? r.A : r.B);
    }
}
