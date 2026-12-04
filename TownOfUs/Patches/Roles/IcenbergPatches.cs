using HarmonyLib;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Modules.ControlSystem;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch]
public static class IcenbergPatches
{
    // Postfixes run even when another patch skipped the original, so this also wins over menus that allow moving.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CanMove), MethodType.Getter)]
    [HarmonyPostfix]
    public static void FrozenCanMovePostfix(PlayerControl __instance, ref bool __result)
    {
        if (__result && !MeetingHud.Instance && IcenbergFrozenModifier.IsFrozen(__instance))
        {
            __result = false;
        }
    }

    // A player frozen inside a vent stays in that vent instead of moving through the vent network.
    [HarmonyPatch(typeof(Vent), nameof(Vent.TryMoveToVent))]
    [HarmonyPrefix]
    public static bool FrozenVentMovePrefix(ref bool __result)
    {
        if (!IcenbergFrozenModifier.IsFrozen(PlayerControl.LocalPlayer))
        {
            return true;
        }

        __result = false;
        return false;
    }

    // Also covers players moved by someone else (Parasite, Puppeteer), whose movement does not check CanMove.
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.FixedUpdate))]
    [HarmonyPostfix]
    public static void FrozenPhysicsPostfix(PlayerPhysics __instance)
    {
        var player = __instance.myPlayer;
        if (!player || player.Data == null || TimeLordRewindSystem.IsRewinding)
        {
            return;
        }

        // Other clients follow the owner's position, so only the client that moves this player holds it.
        var movedHere = player.AmOwner || ParasiteControlState.IsControlled(player.PlayerId, out _) ||
                        PuppeteerControlState.IsControlled(player.PlayerId, out _);
        if (movedHere && IcenbergFrozenModifier.CanBeHeld(player) && __instance.body != null &&
            player.TryGetModifier<IcenbergFrozenModifier>(out var frozen))
        {
            // Walls still stop the slide, because the physics step handles the collision.
            __instance.body.velocity = frozen.SlideVelocity;
        }
    }
}
