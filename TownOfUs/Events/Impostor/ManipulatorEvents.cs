using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Networking;
using MiraAPI.Events.Vanilla.Usables;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;

namespace TownOfUs.Events.Impostor;

[HarmonyPatch]
public static class ManipulatorEvents
{
    // Resolve each successful kill once, before its animation. By AfterMurderEvent the
    // killer may already be under a different manipulation.
    [HarmonyPatch(typeof(KillAnimation), nameof(KillAnimation.CoPerformKill))]
    [HarmonyPrefix]
    public static void ReleaseAfterVanillaKill(PlayerControl source, PlayerControl target)
    {
        ReleaseAfterKill(source, target);
    }

    [HarmonyPatch(typeof(CustomMurderRpc), nameof(CustomMurderRpc.CoPerformCustomKill))]
    [HarmonyPrefix]
    public static void ReleaseAfterKill(PlayerControl source, PlayerControl target)
    {
        if (source == target || !source.TryGetModifier<ManipulatedModifier>(out var manipulated))
        {
            return;
        }

        manipulated.RemoveSelf();
    }

    /// <summary>From the moment of infection the manipulated player cannot call a meeting with the emergency button.</summary>
    [RegisterEvent]
    public static void PlayerCanUseEventHandler(PlayerCanUseEvent @event)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.HasModifier<ManipulatedModifier>())
        {
            return;
        }

        var console = @event.Usable.TryCast<SystemConsole>();
        if (console != null && console.MinigamePrefab && console.MinigamePrefab.TryCast<EmergencyMinigame>())
        {
            @event.Cancel();
        }
    }
}
