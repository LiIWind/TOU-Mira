using MiraAPI.Events;
using MiraAPI.Events.Mira;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using TownOfUs.Buttons.Neutral;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Neutral;

namespace TownOfUs.Events.Neutral;

public static class RussianRouletteEvents
{
    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent _)
    {
        CustomButtonSingleton<RussianRoulettePullButton>.Instance.ResetAnimation();
    }

    /// <summary>
    /// A Cleric barrier, Warden fortify or Survivor vest cancels the click. The pull still happens and counts as a
    /// blank. Runs after the protections, so the full cooldown replaces their short one.
    /// </summary>
    [RegisterEvent(100)]
    public static void MiraButtonCancelledEventHandler(MiraButtonCancelledEvent @event)
    {
        if (@event.Button is not RussianRoulettePullButton button || button.Target is not { } target || !target ||
            MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        if (target.HasModifier<ClericBarrierModifier>() || target.HasModifier<WardenFortifiedModifier>() ||
            target.HasModifier<SurvivorVestModifier>())
        {
            button.PullAtProtectedTarget(target);
        }
    }
}
