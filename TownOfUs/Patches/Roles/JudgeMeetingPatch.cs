using HarmonyLib;
using TownOfUs.Modules;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch(typeof(MeetingHud))]
public static class JudgeMeetingPatch
{
    [HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(nameof(MeetingHud.Update))]
    public static void Freeze(MeetingHud __instance) => JudgeMeeting.Freeze(__instance);

    [HarmonyPostfix, HarmonyPatch(nameof(MeetingHud.Update))]
    public static void Tick(MeetingHud __instance) => JudgeMeeting.Update(__instance);
}
