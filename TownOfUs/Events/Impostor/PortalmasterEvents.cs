using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using TownOfUs.Modules.Portals;
using TownOfUs.Modules;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

public static class PortalmasterEvents
{
    [RegisterEvent]
    public static void RoundStart(RoundStartEvent e) => PortalRuntime.StartRound(e.TriggeredByIntro);

    [RegisterEvent]
    public static void Meeting(StartMeetingEvent e) => PortalRuntime.ClearAll();

    [RegisterEvent]
    public static void End(GameEndEvent e) => PortalRuntime.ClearAll();

    [RegisterEvent]
    public static void Death(PlayerDeathEvent e)
    {
        if (e.Player) PortalRuntime.ClearOwner(e.Player.PlayerId, e.Player.GetRoleWhenAlive() is PortalmasterRole);
    }

    [RegisterEvent]
    public static void Leave(PlayerLeaveEvent e)
    {
        var player = e.ClientData?.Character;
        if (player != null && player) PortalRuntime.ClearOwner(player.PlayerId);
    }
}
