using HarmonyLib;
using TownOfUs.Modules.Chronologist;
using UnityEngine;

namespace TownOfUs.Patches.Roles;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class ChronologistPatch
{
    [HarmonyPostfix]
    public static void Postfix() => ChronologistSession.Tick(Time.time);
}
