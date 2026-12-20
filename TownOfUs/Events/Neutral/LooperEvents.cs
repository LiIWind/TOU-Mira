using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using TownOfUs.Modules;

namespace TownOfUs.Events.Neutral;

public static class LooperEvents
{
    [RegisterEvent(100)]
    public static void Start(RoundStartEvent ev) => LooperSession.StartRound(ev.TriggeredByIntro);

    [RegisterEvent]
    public static void Meeting(StartMeetingEvent ev) => LooperSession.CancelAll();

    [RegisterEvent]
    public static void Death(PlayerDeathEvent ev) => LooperSession.Cancel(ev.Player);

    [RegisterEvent]
    public static void Leave(PlayerLeaveEvent ev) => LooperSession.Cancel(ev.ClientData?.Character);

    [RegisterEvent]
    public static void End(GameEndEvent ev) => LooperSession.Clear();
}
