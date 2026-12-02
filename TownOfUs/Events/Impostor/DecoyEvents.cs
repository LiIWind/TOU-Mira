using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

public static class DecoyEvents
{
    [RegisterEvent(-100)]
    public static void ReportBodyEventHandler(ReportBodyEvent @event)
    {
        // Raised on the reporter's client and again on the host. PlayerControl.ReportDeadBody accepts a living target,
        // so every other report of a decoy simply goes through.
        if (@event.Target != null && @event.Body == null && @event.Reporter.IsImpostorAligned() &&
            DeadBodyUtils.HasFake(@event.Target.PlayerId) &&
            !OptionGroupSingleton<DecoyOptions>.Instance.DecoyCanBeReportedByImpostors)
        {
            @event.Cancel();
        }
    }

    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent _)
    {
        // Runs on every client, so no RPC is needed.
        DecoyRole.RemoveAllDecoys();
    }

    [RegisterEvent(-100)]
    public static void PlayerDeathEventHandler(PlayerDeathEvent @event)
    {
        DecoyRole.RemoveDecoysImitating(@event.Player.PlayerId);
    }

    [RegisterEvent]
    public static void PlayerLeaveEventHandler(PlayerLeaveEvent @event)
    {
        var player = @event.ClientData?.Character;
        if (player != null)
        {
            DecoyRole.RemoveDecoysImitating(player.PlayerId);
        }
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
public static class DecoyStartMeetingPatch
{
    [HarmonyPrefix]
    public static void Prefix(NetworkedPlayerInfo target)
    {
        DecoyRole.RemoveUnreportedDecoys(target ? target.PlayerId : null);
    }
}

/// <summary>
/// Central filter for MiraAPI's body lookups, so that their users (body-targeting buttons, MiraAPI's own death, murder
/// and report events) never get a fake body.
/// </summary>
[HarmonyPatch(typeof(Helpers))]
public static class DeadBodyHelperPatches
{
    [HarmonyPatch(nameof(Helpers.GetBodyById))]
    [HarmonyPostfix]
    public static void GetBodyByIdPostfix(byte id, ref DeadBody? __result)
    {
        if (DeadBodyUtils.IsFake(__result))
        {
            __result = DeadBodyUtils.RealBodies().FirstOrDefault(x => x.ParentId == id);
        }
    }

    [HarmonyPatch(nameof(Helpers.GetNearestDeadBodies))]
    [HarmonyPostfix]
    public static void GetNearestDeadBodiesPostfix(List<DeadBody> __result)
    {
        __result.RemoveAll(DeadBodyUtils.IsFake);
    }
}

/// <summary>
/// The vanilla Detective records every body on the map when the role is assigned mid-game.
/// </summary>
[HarmonyPatch(typeof(DetectiveRole), nameof(DetectiveRole.Initialize))]
public static class DecoyDetectivePatch
{
    [HarmonyPostfix]
    public static void Postfix()
    {
        var controller = DetectiveLocationsController.Instance;
        if (!controller || controller.DeadBodyInfos == null)
        {
            return;
        }

        for (var i = controller.DeadBodyInfos.Count - 1; i >= 0; i--)
        {
            if (DeadBodyUtils.HasFake(controller.DeadBodyInfos[i].victimID))
            {
                controller.DeadBodyInfos.RemoveAt(i);
            }
        }
    }
}
