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

    [RegisterEvent]
    public static void PlayerLeaveEventHandler(PlayerLeaveEvent @event)
    {
        var player = @event.ClientData?.Character;
        if (player != null && !player.HasDied())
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

        var realBodies = DeadBodyUtils.RealBodies().Select(x => x.ParentId).ToHashSet();
        for (var i = controller.DeadBodyInfos.Count - 1; i >= 0; i--)
        {
            // With a real body of the same player on the map, one entry stays.
            var victimId = controller.DeadBodyInfos[i].victimID;
            if (DeadBodyUtils.HasFake(victimId) &&
                (!realBodies.Contains(victimId) || controller.DeadBodyInfos.ToArray().Count(x => x.victimID == victimId) > 1))
            {
                controller.DeadBodyInfos.RemoveAt(i);
            }
        }
    }
}
