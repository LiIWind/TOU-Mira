using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Usables;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;

namespace TownOfUs.Events.Impostor;

public static class ManipulatorEvents
{
    /// <summary>
    /// Runs on every client. Any successful kill by the manipulated player frees them; a kill stopped by a shield
    /// never reaches this event, so it does not count.
    /// </summary>
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        var source = @event.Source;
        if (source == @event.Target || !source.TryGetModifier<ManipulatedModifier>(out var manipulated))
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
