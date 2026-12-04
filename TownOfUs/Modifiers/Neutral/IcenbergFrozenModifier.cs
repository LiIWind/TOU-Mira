using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Modifiers.Neutral;

/// <summary>
/// Added on every client at the same time, so each one runs its own timer and removes it on its own.
/// </summary>
public sealed class IcenbergFrozenModifier : DisabledModifier
{
    public static readonly Color FrostColor = new Color32(0, 120, 255, 255);

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.IcenbergFrozen", "Frozen");
    public override float Duration => OptionGroupSingleton<IcenbergOptions>.Instance.FreezeDuration;
    public override bool AutoStart => true;
    public override bool HideOnUi => false;
    public override bool CanUseAbilities => false;
    public override bool CanReport => false;

    public override string GetDescription()
    {
        return MiraLocaleManager.Get("TownOfUsMira.Role.IcenbergFrozenDescription", "You are frozen!");
    }

    public override void OnActivate()
    {
        base.OnActivate();
        StopInPlace(Player);

        if (!Player.AmOwner)
        {
            return;
        }

        if (Minigame.Instance)
        {
            Minigame.Instance.Close();
        }

        Coroutines.Start(MiscUtils.CoFlash(FrostColor, 0.75f, 0.4f));
        var notif = Helpers.CreateAndShowNotification(
            $"<b>{FrostColor.ToTextColor()}{GetDescription()}</color></b>", Color.white,
            new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Juggernaut);
        notif.AdjustNotification();
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }

    public static bool IsFrozen(PlayerControl? player)
    {
        return player && player!.HasModifier<IcenbergFrozenModifier>();
    }

    public static void StopInPlace(PlayerControl player)
    {
        if (!player || player.MyPhysics == null)
        {
            return;
        }

        if (player.AmOwner && player.NetTransform)
        {
            player.NetTransform.Halt();
        }

        if (player.MyPhysics.body != null && CanBeHeld(player))
        {
            player.MyPhysics.body.velocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Vents, ladders and moving platforms run their own movement; stopping them half way would leave the
    /// player stuck in a wall or in the air, so those finish normally.
    /// </summary>
    public static bool CanBeHeld(PlayerControl player)
    {
        return !player.inVent && !player.walkingToVent && !player.onLadder && !player.inMovingPlat;
    }
}
