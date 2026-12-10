using System.Collections;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Events.Vanilla.Usables;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Modifiers;
using Reactor.Utilities;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Events.Crewmate;

public static class PlumberEvents
{
    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            PlumberRole.ClearAll();
        }
    }

    [RegisterEvent]
    public static void CompleteTaskEvent(CompleteTaskEvent @event)
    {
        if (@event.Player.AmOwner && @event.Player.Data.Role is PlumberRole &&
            OptionGroupSingleton<PlumberOptions>.Instance.TaskUses)
        {
            var button = CustomButtonSingleton<PlumberBlockButton>.Instance;
            ++button.UsesLeft;
            ++button.ExtraUses;
            button.SetUses(button.UsesLeft);
        }
    }

    [RegisterEvent]
    public static void PlayerCanUseEventHandler(PlayerCanUseEvent @event)
    {
        if (!@event.IsVent)
        {
            return;
        }

        var vent = @event.Usable.TryCast<Vent>();

        if (vent == null)
        {
            return;
        }

        // Trapped vents look and work like any other until someone steps in.
        // Vents are checked while the map loads, before LocalPlayer is assigned.
        var local = PlayerControl.LocalPlayer;
        if (PlumberRole.VentFlushSet.Contains(vent.Id) || (local && local.HasModifier<PlumberTrappedModifier>()))
        {
            @event.Cancel();
        }
    }

    [RegisterEvent]
    public static void EnterVentEventHandler(EnterVentEvent @event)
    {
        var player = @event.Player;
        var vent = @event.Vent;
        if (vent == null || !player || !player.AmOwner || player.Data.Role is PlumberRole ||
            !PlumberRole.VentsBlocked.ContainsKey(vent.Id))
        {
            return;
        }

        Coroutines.Start(CoSpringTrap(player, vent.Id));
    }

    // Thrown out once the way in is over, so the vent is left normally.
    private static IEnumerator CoSpringTrap(PlayerControl player, int ventId)
    {
        for (var i = 0; i < 60 && player && !player.inVent; i++)
        {
            yield return null;
        }

        if (!player || player.HasDied())
        {
            yield break;
        }

        if (player.inVent && Vent.currentVent)
        {
            Vent.currentVent.SetButtons(false);
            player.MyPhysics.RpcExitVent(Vent.currentVent.Id);
        }

        PlumberRole.RpcPlumberTrapSprung(player, ventId);
    }

    [RegisterEvent]
    public static void EjectionEventHandler(EjectionEvent _)
    {
        if (OptionGroupSingleton<PlumberOptions>.Instance.BarricadeRoundDuration > 0)
        {
            var unblockedVents = new HashSet<int>();
            foreach (var (ventId, rounds) in PlumberRole.VentsBlocked)
            {
                if (rounds == 1)
                {
                    unblockedVents.Add(ventId);
                    PlumberRole.Barricades.Remove(ventId, out var barricade);
                    UnityEngine.Object.Destroy(barricade);
                    continue;
                }

                PlumberRole.VentsBlocked[ventId] -= 1;
            }

            foreach (var vent in unblockedVents)
            {
                PlumberRole.VentsBlocked.Remove(vent);
            }

            PlumberRole.VentFlushSet.Clear();
        }

        foreach (var plumber in CustomRoleUtils.GetActiveRolesOfType<PlumberRole>())
        {
            plumber.SetupBarricades();
        }
    }
}