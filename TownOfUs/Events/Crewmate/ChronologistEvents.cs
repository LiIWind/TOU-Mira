using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modules.Chronologist;

namespace TownOfUs.Events.Crewmate;

public static class ChronologistEvents
{
    [RegisterEvent]
    public static void Start(RoundStartEvent e) => ChronologistSession.StartRound(e.TriggeredByIntro);

    [RegisterEvent]
    public static void Meeting(StartMeetingEvent e) => ChronologistSession.EndRound();

    [RegisterEvent]
    public static void End(GameEndEvent e) => ChronologistSession.EndGame();

    [RegisterEvent]
    public static void ClientEnd(ClientGameEndEvent e) => ChronologistSession.EndGame();

    [RegisterEvent]
    public static void Leave(PlayerLeaveEvent e) => ChronologistSession.Leave(e.ClientData.Character);

    [RegisterEvent]
    public static void Death(PlayerDeathEvent e) => ChronologistSession.Death(e.Player, e.DeathReason == DeathReason.Kill);

    [RegisterEvent]
    public static void Murder(AfterMurderEvent e) => ChronologistSession.Murder(e.Target, e.Framed ?? e.Source);
}
