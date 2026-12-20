using HarmonyLib;
using TownOfUs.Modules;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch]
public static class LooperPatch
{
    [HarmonyPostfix, HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    public static void Update(PlayerControl __instance)
    {
        if (__instance.AmOwner) LooperSession.Tick();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(TimeLordRewindSystem), nameof(TimeLordRewindSystem.StartRewind))]
    public static void Rewind() => LooperSession.CancelAll();
}
