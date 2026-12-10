using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Roles;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

public static class NinjaEvents
{
    [RegisterEvent]
    public static void EjectionEventHandler(EjectionEvent _)
    {
        CustomRoleUtils.GetActiveRolesOfType<NinjaRole>().Do(x => x.Clear());
    }

    [RegisterEvent]
    public static void PlayerDeathEventHandler(PlayerDeathEvent _)
    {
        CustomRoleUtils.GetActiveRolesOfType<NinjaRole>().Do(x => x.CheckDeadMarked());
    }
}
