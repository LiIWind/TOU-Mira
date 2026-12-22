using HarmonyLib;
using MiraAPI.GameOptions;
using TownOfUs.Options;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.IsValidTarget))]
public static class ImpostorValidTargetPatch
{
    public static bool Prefix(ImpostorRole __instance, [HarmonyArgument(0)] NetworkedPlayerInfo target,
        ref bool __result)
    {
        // An impostor never targets the Cat that joined the impostors, and the Impostor Cat never targets impostors.
        if (target != null && (SchrodingerCatRole.IsAlliedWith(target.Object, __instance.Player) ||
                               SchrodingerCatRole.IsAlliedWith(__instance.Player, target.Object)))
        {
            __result = false;
            return false;
        }

        if (OptionGroupSingleton<GeneralOptions>.Instance.ImpsKnowRoles &&
            !OptionGroupSingleton<GeneralOptions>.Instance.FFAImpostorMode &&
            target?.Object.IsRetaliationTarget() != true)
        {
            return true;
        }

        __result = target is { Disconnected: false, IsDead: false } &&
                   target.PlayerId != __instance.Player.PlayerId && target.Role && target.Object &&
                   !target.Object.inVent && !target.Object.inMovingPlat;
        return false;
    }
}