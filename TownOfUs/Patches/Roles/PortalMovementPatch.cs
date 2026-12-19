using HarmonyLib;
using TownOfUs.Modules.Portals;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.FixedUpdate))]
public static class PortalMovementPatch
{
    [HarmonyPostfix]
    public static void Postfix(PlayerPhysics __instance)
    {
        var player = __instance.myPlayer;
        if (player && player.AmOwner && player == PlayerControl.LocalPlayer) PortalRuntime.Tick(player);
    }
}
