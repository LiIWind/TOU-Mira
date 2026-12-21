using System.Reflection;
using HarmonyLib;
using TownOfUs.Modules.Chronologist;
using TownOfUs.Modules.Portals;

namespace TownOfUs.Patches.Roles;

// Local warps and received warps can use different SnapTo overloads.
// Invalidating a sample twice is harmless and preserves portal immunity.
[HarmonyPatch]
public static class TeleportSamplePatch
{
    [HarmonyTargetMethods]
    public static IEnumerable<MethodBase> TargetMethods() =>
        AccessTools.GetDeclaredMethods(typeof(CustomNetworkTransform))
            .Where(m => m.Name is nameof(CustomNetworkTransform.SnapTo) or nameof(CustomNetworkTransform.RpcSnapTo));

    [HarmonyPostfix]
    public static void Postfix(CustomNetworkTransform __instance)
    {
        var player = __instance.myPlayer;
        if (!player) return;
        if (player.AmOwner) PortalRuntime.Teleported();
        ChronologistSession.Teleported(player.PlayerId);
    }
}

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
