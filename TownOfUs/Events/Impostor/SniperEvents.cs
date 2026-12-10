using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

public static class SniperEvents
{
    // The Sniper's shot and normal kill share one cooldown: a kill also resets the Aim button.
    [RegisterEvent]
    public static void AfterMurderEventHandler(AfterMurderEvent @event)
    {
        if (@event.Source is not { AmOwner: true, Data.Role: SniperRole } || @event.Source == @event.Target)
        {
            return;
        }

        var button = CustomButtonSingleton<SniperAimButton>.Instance;
        button.SetTimer(button.Cooldown);
    }
}
