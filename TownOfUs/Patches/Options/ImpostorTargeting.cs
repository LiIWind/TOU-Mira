using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Options;
using TownOfUs.Options.Maps;
using TownOfUs.Options.Modifiers.Alliance;
using TownOfUs.Roles.Impostor;
using TownOfUs.Utilities.Appearances;

namespace TownOfUs.Patches.Options;

// Is there a better way I can do this??
[HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.IsValidTarget))]
public static class ImpostorTargeting
{
    public static void Postfix(ImpostorRole __instance, NetworkedPlayerInfo target, ref bool __result)
    {
        // Even in camouflage or FFA, only the dedicated Betray button can hit another impostor.
        if (__instance.Player?.Data?.Role is SoloImpostorRole && target?.Object?.IsImpostor() == true)
        {
            __result = false;
            return;
        }

        var genOpt = OptionGroupSingleton<GeneralOptions>.Instance;
        var saboOpt = OptionGroupSingleton<AdvancedSabotageOptions>.Instance;
        var loveOpt = OptionGroupSingleton<LoversOptions>.Instance;

        __result &=
            !(!loveOpt.LoversKillEachOther && target?.Object?.IsLover() == true &&
              PlayerControl.LocalPlayer.IsLover()) &&
            !(target?.Object?.TryGetModifier<DisabledModifier>(out var mod) == true && !mod.CanBeInteractedWith) &&
            (target?.Object?.IsImpostorAligned() == false ||
             target?.Object.IsRetaliationTarget() == true ||
             genOpt.FFAImpostorMode ||
             (PlayerControl.LocalPlayer.IsLover() && loveOpt.LoverKillTeammates) ||
             (saboOpt.KillDuringCamoComms && target?.Object?.GetAppearanceType() == TownOfUsAppearances.Camouflage));
    }
}