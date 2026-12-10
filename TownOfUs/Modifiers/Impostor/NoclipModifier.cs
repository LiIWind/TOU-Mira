using System.Collections;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using Reactor.Utilities;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modifiers.Impostor;

/// <summary>
/// Added on every client, otherwise the others would see the Noclip stop at the wall. Ending inside a wall or off
/// the map moves the Noclip to the nearest place where players can stand.
/// Cannot be transported, as that would leave someone else inside the wall, and cannot be taken over by the
/// Puppeteer or the Parasite, whose movement would carry the Noclip through walls past the end.
/// </summary>
public sealed class NoclipModifier : TimedModifier, IUntransportable, IUncontrollable
{
    private Vector2 _startPosition;
    private Vector2 _startFloor;

    public override string ModifierName => "Noclip";
    public override float Duration => OptionGroupSingleton<NoclipOptions>.Instance.NoclipDuration;
    public override bool HideOnUi => true;

    public override void OnActivate()
    {
        _startPosition = Player.transform.position;
        _startFloor = Player.GetTruePosition();
    }

    public override void FixedUpdate()
    {
        // A trigger goes through walls, while a disabled collider would also make the player impossible to target.
        Player.Collider.isTrigger = true;
        base.FixedUpdate();
    }

    public override void OnDeath(DeathReason reason)
    {
        // Killed inside a wall, the body would be out of everyone's reach.
        Coroutines.Start(CoFreeBody(Player, _startFloor));
        StopTimer();
    }

    public override void OnMeetingStart()
    {
        StopTimer();
    }

    public override void OnDeactivate()
    {
        Player.Collider.isTrigger = false;
        if (!Player.AmOwner)
        {
            return;
        }

        var button = CustomButtonSingleton<NoclipButton>.Instance;
        if (button.EffectActive)
        {
            button.ResetCooldownAndOrEffect();
        }

        if (ShipStatus.Instance && !Player.HasDied() && !MeetingHud.Instance && !ExileController.Instance &&
            IcenbergFrozenModifier.CanBeHeld(Player))
        {
            var feet = Player.GetTruePosition();
            var toCentre = Player.Collider && Player.Collider.enabled
                ? (Vector2)Player.Collider.bounds.center - feet
                : Vector2.zero;
            var exit = NoclipGeometry.ChooseExit(feet, toCentre, _startFloor, Player);

            // Sent even when the Noclip stands somewhere fine: the others see them a moment late, and a copy still
            // inside a wall on someone's screen when the walls come back would stay stuck there.
            // The game places the player by the transform, which sits a little above the feet.
            var offset = (Vector2)Player.transform.position - feet;
            Player.NetTransform.RpcSnapTo(exit.HasValue ? exit.Value + offset : _startPosition);
        }
    }

    // The body is made after the death, so it is looked for a moment later. Every client moves its own copy.
    private static IEnumerator CoFreeBody(PlayerControl player, Vector2 startFloor)
    {
        var playerId = player.PlayerId;
        for (var i = 0; i < 10; i++)
        {
            yield return null;
            var body = Object.FindObjectsOfType<DeadBody>().FirstOrDefault(x => x.ParentId == playerId);
            if (!body)
            {
                continue;
            }

            if (ShipStatus.Instance && !MeetingHud.Instance)
            {
                var feet = body.TruePosition;
                var exit = NoclipGeometry.ChooseExit(feet, Vector2.zero, startFloor, player) ?? startFloor;
                if (exit != feet)
                {
                    var target = exit + ((Vector2)body.transform.position - feet);
                    body.transform.position = new Vector3(target.x, target.y, body.transform.position.z);
                }
            }

            yield break;
        }
    }
}

public static class NoclipEvents
{
    /// <summary>
    /// Walls go back to being walls for everyone not walking through them at the start of each round, whatever
    /// ended the ability (a safety net, the modifier normally does it itself).
    /// </summary>
    [RegisterEvent]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.Collider && player.Collider.isTrigger && !player.HasModifier<NoclipModifier>())
            {
                player.Collider.isTrigger = false;
            }
        }
    }
}
