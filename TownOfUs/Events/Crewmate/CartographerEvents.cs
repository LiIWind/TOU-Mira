using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Events.Crewmate;

public static class CartographerEvents
{
    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent _)
    {
        CustomRoleUtils.GetActiveRolesOfType<CartographerRole>().Do(role =>
        {
            role.Report();
            role.ClearMarkers();
        });
    }

    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent _)
    {
        if (PlayerControl.LocalPlayer.Data.Role is CartographerRole)
        {
            CustomButtonSingleton<CartographerPlaceMarkerButton>.Instance
                .SetUses((int)OptionGroupSingleton<CartographerOptions>.Instance.MarkersPerRound);
        }
    }
}
