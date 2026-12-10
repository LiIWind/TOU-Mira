using HarmonyLib;

namespace TownOfUs.Patches.Misc;

/// <summary>
/// A hat can have its own picture for facing left (for Corsac Cosmetics, the "name.left" file next to "name.png"),
/// drawn already the right way round, like a shirt number that must not read backwards. The game would flip it
/// again, so it is shown unflipped.
/// </summary>
[HarmonyPatch(typeof(HatParent))]
public static class HatLeftImagePatch
{
    [HarmonyPatch(nameof(HatParent.LateUpdate))]
    [HarmonyPostfix]
    public static void LateUpdatePostfix(HatParent __instance)
    {
        KeepLeftImageUnflipped(__instance);
    }

    [HarmonyPatch(nameof(HatParent.FlipX), MethodType.Setter)]
    [HarmonyPostfix]
    public static void FlipXPostfix(HatParent __instance)
    {
        KeepLeftImageUnflipped(__instance);
    }

    private static void KeepLeftImageUnflipped(HatParent hat)
    {
        try
        {
            var front = hat.FrontLayer;
            if (!front || !front.flipX || !front.sprite || hat.viewAsset == null)
            {
                return;
            }

            var view = hat.viewAsset.GetAsset();
            if (view && view.LeftMainImage && front.sprite == view.LeftMainImage)
            {
                front.flipX = false;
            }
        }
        catch
        {
            // The hat may still be loading.
        }
    }
}
