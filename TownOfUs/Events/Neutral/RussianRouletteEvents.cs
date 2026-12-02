using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;
using TownOfUs.Buttons.Neutral;

namespace TownOfUs.Events.Neutral;

public static class RussianRouletteEvents
{
    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent _)
    {
        CustomButtonSingleton<RussianRoulettePullButton>.Instance.ResetAnimation();
    }
}
