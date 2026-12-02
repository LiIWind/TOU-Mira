using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using InnerNet;
using UnityEngine;

namespace TownOfUs.Events.Neutral;

/// <summary>
/// Host-only counting of sabotage time. Every client stores the value synced by <see cref="AnarchistRole.RpcSyncProgress"/>,
/// so after a host migration the new host continues from the last synced value.
/// </summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class AnarchistHudPatch
{
    [HarmonyPostfix]
    public static void Postfix()
    {
        if (!AmongUsClient.Instance || !AmongUsClient.Instance.AmHost ||
            (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started && !TutorialManager.InstanceExists) ||
            !ShipStatus.Instance || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        var roles = CustomRoleUtils.GetActiveRolesOfType<AnarchistRole>().ToList();
        if (roles.Count == 0)
        {
            return;
        }

        var doors = OptionGroupSingleton<AnarchistOptions>.Instance.DoorsCountTowardProgress;
        if (!SabotageUtils.IsAnySabotageActive(doors))
        {
            return;
        }

        foreach (var role in roles)
        {
            if (!role.Player || role.Player.HasDied())
            {
                continue;
            }

            var before = role.SabotageSeconds;
            role.SabotageSeconds += Time.deltaTime;

            if ((int)role.SabotageSeconds > (int)before)
            {
                AnarchistRole.RpcSyncProgress(role.Player, role.SabotageSeconds);
            }
        }
    }
}
