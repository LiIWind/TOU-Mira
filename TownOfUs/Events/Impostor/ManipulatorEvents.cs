using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Usables;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using TownOfUs.Modifiers.Impostor;

namespace TownOfUs.Events.Impostor;

[HarmonyPatch]
public static class ManipulatorEvents
{
    // These hooks also cover kills made with the player's own role.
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
        source.GetModifier<ManipulatedModifier>()?.ReleaseAfterKill(target);
    }

    // The animation hook isn't the only path to a kill. Match late events to attempts
    // seen by this modifier so a previous kill never clears a new manipulation.
    [RegisterEvent]
    public static void BeforeMurderEventHandler(BeforeMurderEvent @event)
    {
        if (@event.Source != @event.Target && !@event.Target.HasDied())
        {
            @event.Source.GetModifier<ManipulatedModifier>()?.ObserveAttack(@event.Target);
        }
    }

    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        @event.Source.GetModifier<ManipulatedModifier>()?.ReleaseAfterKill(@event.Target, afterAnimation: true);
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
