using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Map;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using Reactor.Utilities;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Events.Crewmate;

public static class AlchemistEvents
{
    private static readonly HashSet<SystemTypes> SabotageSystems =
    [
        SystemTypes.Electrical, SystemTypes.Reactor, SystemTypes.Laboratory, SystemTypes.LifeSupp,
        SystemTypes.Comms, SystemTypes.HeliSabotage,
    ];

    /// <summary>Every finished task gives a Catalyst.</summary>
    [RegisterEvent]
    public static void CompleteTaskEventHandler(CompleteTaskEvent @event)
    {
        if (!@event.Player.AmOwner || @event.Player.Data.Role is not AlchemistRole role)
        {
            return;
        }

        role.AddIngredients(new AlchemistIngredients(1, 0, 0));
    }

    /// <summary>Working on a sabotage console remembers it; the Essence comes once the sabotage is over.</summary>
    [RegisterEvent]
    public static void UpdateSystemEventHandler(UpdateSystemEvent @event)
    {
        var player = @event.Player;
        if (!player || !player.AmOwner || player.Data.Role is not AlchemistRole role ||
            !SabotageSystems.Contains(@event.SystemType) || !AlchemistRole.HasSabotageTask(player))
        {
            return;
        }

        role.TouchedSabotage = true;
    }

    /// <summary>
    /// The Shield potion blocks every attack until the next meeting. Runs on every client, after the other protections.
    /// </summary>
    [RegisterEvent(400)]
    public static void BeforeMurderEventHandler(BeforeMurderEvent @event)
    {
        var source = @event.Source;
        var target = @event.Target;
        if (@event.IsCancelled || MeetingHud.Instance || ExileController.Instance || source == target ||
            !target.TryGetModifier<AlchemistShieldModifier>(out var shield))
        {
            return;
        }

        @event.Cancel();

        if (source.AmOwner)
        {
            source.SetKillTimer(OptionGroupSingleton<GeneralOptions>.Instance.TempSaveCdReset);
        }

        ShowBlockedAttack(source, shield);
    }

    internal static void ShowBlockedAttack(PlayerControl source, AlchemistShieldModifier shield)
    {
        if (shield.Player.AmOwner)
        {
            shield.PlayImpact();
        }

        if (source.AmOwner || shield.Player.AmOwner)
        {
            Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.Alchemist, alpha: 0.5f));
        }
    }
}
