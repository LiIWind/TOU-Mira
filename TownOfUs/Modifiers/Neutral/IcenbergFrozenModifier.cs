using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;
using Object = UnityEngine.Object;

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
        CaptureSlide();

        if (!Player.AmOwner)
        {
            return;
        }

        if (Minigame.Instance)
        {
            Minigame.Instance.Close();
        }

        SetOverlay(true);
        var notif = Helpers.CreateAndShowNotification(
            $"<b>{FrostColor.ToTextColor()}{GetDescription()}</color></b>", Color.white,
            new Vector3(0f, 1f, -20f), spr: LilWindAssets.IcenbergIcon);
        notif.AdjustNotification();
    }

    public override void OnDeactivate()
    {
        base.OnDeactivate();
        if (Player.AmOwner)
        {
            SetOverlay(false);
        }
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }

    // A separate overlay from the shared flash, so a Grenadier flash ending does not clear the frost.
    private static SpriteRenderer? _overlay;

    private static void SetOverlay(bool show)
    {
        if (!show)
        {
            if (_overlay)
            {
                _overlay!.enabled = false;
            }

            return;
        }

        if (!HudManager.InstanceExists || !HudManager.Instance.FullScreen)
        {
            return;
        }

        if (!_overlay)
        {
            _overlay = Object.Instantiate(HudManager.Instance.FullScreen, HudManager.Instance.FullScreen.transform.parent);
            _overlay.name = "IcenbergFrostOverlay";
            _overlay.transform.localScale *= 10f;
        }

        var color = FrostColor;
        color.a = 0.35f;
        _overlay!.color = color;
        _overlay.gameObject.SetActive(true);
        _overlay.enabled = true;
    }

    public static bool IsFrozen(PlayerControl? player)
    {
        return player && player!.HasModifier<IcenbergFrozenModifier>();
    }

    /// <summary>
    /// The player slides on in the direction and at the speed they were moving when frozen.
    /// Someone standing still stays where they are.
    /// </summary>
    public Vector2 SlideVelocity { get; private set; }

    private void CaptureSlide()
    {
        var body = Player.MyPhysics?.body;
        if (body == null || !CanBeHeld(Player) || body.velocity.sqrMagnitude < 0.01f)
        {
            SlideVelocity = Vector2.zero;
            return;
        }

        SlideVelocity = body.velocity;
    }

    /// <summary>
    /// Vents, ladders and moving platforms run their own movement; stopping them half way would leave the
    /// player stuck in a wall or in the air, so those finish normally and the slide does not touch them.
    /// </summary>
    public static bool CanBeHeld(PlayerControl player)
    {
        return !player.inVent && !player.walkingToVent && !player.onLadder && !player.inMovingPlat;
    }
}
