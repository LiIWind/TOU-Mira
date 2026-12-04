using HarmonyLib;
using MiraAPI.GameModes;
using TownOfUs.GameModes;
using UnityEngine;

namespace TownOfUs.Patches.Roles;

/// <summary>
/// Gives the impostor roles that use the game's own kill button their own picture on it.
/// </summary>
[HarmonyPatch]
public static class LilWindKillButtonPatch
{
    private static Sprite? _original;
    private static Sprite? _applied;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void UpdatePostfix(HudManager __instance)
    {
        var killButton = __instance.KillButton;
        if (!killButton || !killButton.graphic)
        {
            return;
        }

        var wanted = GetWantedSprite();
        var current = killButton.graphic.sprite;

        if (wanted)
        {
            if (current == wanted)
            {
                return;
            }

            // Remember the picture that was there before ours, so it can be put back.
            if (!_applied || current != _applied)
            {
                _original = current;
            }

            killButton.graphic.sprite = wanted;
            killButton.graphic.SetCooldownNormalizedUvs();
            _applied = wanted;
        }
        else if (_applied)
        {
            if (current == _applied && _original)
            {
                killButton.graphic.sprite = _original;
                killButton.graphic.SetCooldownNormalizedUvs();
            }

            _applied = null;
            _original = null;
        }
    }

    private static Sprite? GetWantedSprite()
    {
        if (CustomGameModeManager.IsActiveGameMode<TownOfPolusMode>())
        {
            return null;
        }

        var player = PlayerControl.LocalPlayer;
        if (!player || !player.Data || !player.Data.Role || player.Data.IsDead)
        {
            return null;
        }

        return LilWindAssets.VanillaKillButtons.TryGetValue(player.Data.Role.GetType().Name, out var sprite)
            ? sprite.LoadAsset()
            : null;
    }
}
