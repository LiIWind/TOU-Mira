using HarmonyLib;
using TownOfUs.Modules.Components;

namespace TownOfUs.Patches.Roles;

/// <summary>
/// Typing a message must not press the HUD buttons, for example report the body next to the player.
/// </summary>
[HarmonyPatch(typeof(KeyboardJoystick), nameof(KeyboardJoystick.HandleHud))]
public static class AlertWindowPatch
{
    public static bool Prefix()
    {
        return !AlertWindow.IsOpen;
    }
}
