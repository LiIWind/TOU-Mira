using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;
using TownOfUs.Buttons.Crewmate;

namespace TownOfUs.Events.Crewmate;

public static class AlertEvents
{
    // For everyone, as the role can also be gained during the game.
    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        var button = CustomButtonSingleton<AlertSendButton>.Instance;
        if (button.Button)
        {
            button.SetUses(button.MaxUses);
        }
    }
}
