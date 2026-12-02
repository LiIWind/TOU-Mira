using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Events.Crewmate;

public static class PhotographerEvents
{
    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent _)
    {
        CustomRoleUtils.GetActiveRolesOfType<PhotographerRole>().Do(role => role.Report());
    }

    [RegisterEvent]
    public static void EndMeetingEventHandler(EndMeetingEvent _)
    {
        CustomRoleUtils.GetActiveRolesOfType<PhotographerRole>().Do(role => role.ClearPhotos());
        PhotographerMapOverlay.Clear();
    }

    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent _)
    {
        if (PlayerControl.LocalPlayer.Data.Role is PhotographerRole)
        {
            CustomButtonSingleton<PhotographerSnapButton>.Instance
                .SetUses((int)OptionGroupSingleton<PhotographerOptions>.Instance.PhotosPerRound);
        }
    }
}
