using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Networking;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Usables;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;

namespace TownOfUs.Events.Impostor;

[HarmonyPatch]
public static class ManipulatorEvents
{
    /// <summary>
    /// Runs on every client. Any successful kill by the manipulated player frees them; a kill stopped by a shield
    /// never reaches this event, so it does not count.
    /// </summary>
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        ReleaseAfterKill(@event.Source, @event.Target);
    }

    // Mira only schedules this coroutine for a successful kill. The animation can outlast the timer.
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
