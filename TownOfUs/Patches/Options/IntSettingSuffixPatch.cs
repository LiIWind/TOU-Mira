using System.Globalization;
using HarmonyLib;
using MiraAPI.Utilities;
using UnityEngine;

namespace TownOfUs.Patches.Options;

/// <summary>
/// Whole number settings with a percent or distance unit, such as the modifier chances.
/// The game only knows the units up to seconds and shows anything after them as seconds ("0s" instead of "0%").
/// </summary>
[HarmonyPatch(typeof(IntGameSetting), nameof(IntGameSetting.GetValueString))]
public static class IntSettingSuffixPatch
{
    [HarmonyPrefix]
    public static bool Prefix(IntGameSetting __instance, ref string __result, [HarmonyArgument(0)] float value)
    {
        var suffix = (MiraNumberSuffixes)__instance.SuffixType;
        if (suffix is not (MiraNumberSuffixes.Percent or MiraNumberSuffixes.Distance))
        {
            return true;
        }

        if (__instance.ZeroIsInfinity && Mathf.Abs(value) < 0.0001f)
        {
            return true;
        }

        __result = value.ToString(__instance.FormatString, NumberFormatInfo.InvariantInfo) + Helpers.GetSuffix(suffix);
        return false;
    }
}
