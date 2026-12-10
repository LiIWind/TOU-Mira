using System.Collections;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modules;
using TownOfUs.Networking;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Events.Neutral;

public static class PelicanEvents
{
    /// <summary>
    /// Swallowed players die in the meeting, without a body. The host sends the deaths, like Bootlegger poison,
    /// once the meeting intro is over so the nameplates show them dying.
    /// </summary>
    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent @event)
    {
        if (!PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.IsHost())
        {
            return;
        }

        if (ModifierUtils.GetActiveModifiers<PelicanSwallowedModifier>().Any())
        {
            Coroutines.Start(CoKillSwallowedInMeeting());
        }
    }

    private static IEnumerator CoKillSwallowedInMeeting()
    {
        yield return new WaitForSeconds(4.5f);

        if (!MeetingHud.Instance)
        {
            yield break;
        }

        foreach (var swallowed in ModifierUtils.GetActiveModifiers<PelicanSwallowedModifier>().ToList())
        {
            var victim = swallowed.Player;
            var pelican = swallowed.Pelican;
            if (!victim || victim.HasDied() || !pelican)
            {
                continue;
            }

            pelican!.RpcMeetingMurder(victim, MeetingAnimation.PlayerNameplateAnimation,
                CustomTouMurderRpcs.GetRandomMeetingAnim(DeathAnimType.Nameplate), causeOfDeath: "Swallowed");
        }
    }

    /// <summary>The Pelican died: everyone in its belly comes out alive where it last stood.</summary>
    [RegisterEvent]
    public static void PlayerDeathEventHandler(PlayerDeathEvent @event)
    {
        var dead = @event.Player;
        if (!dead || dead.Data == null || dead.GetRoleWhenAlive() is not PelicanRole role)
        {
            return;
        }

        Release(dead.PlayerId, role.LastPosition);
    }

    [RegisterEvent]
    public static void PlayerLeaveEventHandler(PlayerLeaveEvent @event)
    {
        var leaving = @event.ClientData?.Character;
        if (leaving == null || !leaving)
        {
            return;
        }

        // A swallowed player who leaves just stops being swallowed.
        if (leaving.TryGetModifier<PelicanSwallowedModifier>(out var mod))
        {
            leaving.RemoveModifier(mod);
        }

        if (leaving.Data != null && leaving.Data.Role is PelicanRole role)
        {
            Release(leaving.PlayerId, role.LastPosition);
        }
    }

    /// <summary>The game ended with players still swallowed: give them back their camera and visibility.</summary>
    [RegisterEvent]
    public static void GameEndEventHandler(GameEndEvent @event)
    {
        foreach (var swallowed in ModifierUtils.GetActiveModifiers<PelicanSwallowedModifier>().ToList())
        {
            if (swallowed.Player)
            {
                swallowed.Player.RemoveModifier(swallowed);
            }
        }
    }

    /// <summary>Runs on every client; each released player's own client moves them back onto the map.</summary>
    public static void Release(byte pelicanId, Vector2 position)
    {
        foreach (var swallowed in PelicanRole.SwallowedBy(pelicanId))
        {
            if (swallowed.AmOwner && !MeetingHud.Instance && !ExileController.Instance)
            {
                swallowed.NetTransform.RpcSnapTo(position);
            }

            if (swallowed.TryGetModifier<PelicanSwallowedModifier>(out var mod))
            {
                swallowed.RemoveModifier(mod);

                if (swallowed.AmOwner)
                {
                    TouAudio.PlaySound(LilWindAssets.PelicanReleaseSound);
                }
            }
        }
    }
}
