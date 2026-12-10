using System.Globalization;
using HarmonyLib;

namespace TownOfUs.Patches.Options;

[HarmonyPatch]
public static class KillButtonCooldownPatch
{
    [HarmonyPatch(typeof(ActionButton), nameof(ActionButton.SetCoolDown))]
    [HarmonyPostfix]
    public static void Postfix(ActionButton __instance, ref float timer)
    {
        if (__instance != HudManager.Instance.KillButton)
        {
            return;
        }

        if (!__instance.isActiveAndEnabled)
        {
            return;
        }

        if (!LocalSettingsTabSingleton<TouLocalTabButtons>.Instance.PreciseCooldownsToggle.Value)
        {
            return;
        }

        // Below 10 only: "10.0" is too wide for the button and wrapped into "10" with "0" under it.
        if (__instance.isCoolingDown && timer < 10f)
        {
            __instance.cooldownTimerText.enableWordWrapping = false;
            __instance.cooldownTimerText.text = timer.ToString("0.0", NumberFormatInfo.InvariantInfo);
        }
    }
}