using MiraAPI.Utilities;
using TownOfUs.AnimationSystem;
using TownOfUs.Roles.Neutral;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modifiers.Neutral;

/// <summary>
/// A swallowed player: alive, hidden, held off the map and watching through the Pelican's eyes.
/// Added on every client by <see cref="PelicanRole.RpcSwallow"/>; no time limit.
/// </summary>
public sealed class PelicanSwallowedModifier(byte pelicanId) : DisabledModifier
{
    public static readonly Color BellyColor = new Color32(60, 20, 10, 255);

    public byte PelicanId { get; } = pelicanId;

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.PelicanSwallowed", "Swallowed");
    public override bool AutoStart => false;
    public override bool HideOnUi => false;
    public override bool CanUseAbilities => false;
    public override bool CanUseConsoles => false;
    public override bool CanOpenMap => false;
    public override bool CanReport => false;
    public override bool CanBeInteractedWith => false;
    public override bool IsConsideredAlive => true;

    public override string GetDescription()
    {
        return MiraLocaleManager.Get("TownOfUsMira.Role.PelicanInBelly", "You are in the Pelican's belly");
    }

    /// <summary>Each swallowed player gets their own spot far off the map, so they never meet.</summary>
    public static Vector2 HoldingSpot(byte playerId) => new(-400f - playerId * 8f, -400f);

    public PlayerControl? Pelican => MiscUtils.PlayerById(PelicanId);

    public override void OnActivate()
    {
        base.OnActivate();
        // Capture the victim's position before hiding them and moving them off the map.
        PelicanSwallowAnimation.Play(Pelican, Player);
        Hide(true);

        if (!Player.AmOwner)
        {
            return;
        }

        if (Minigame.Instance)
        {
            Minigame.Instance.Close();
        }

        Player.NetTransform.RpcSnapTo(HoldingSpot(Player.PlayerId));
        FollowCamera(Pelican ? Pelican! : Player);
        SetOverlay(true);

        var notif = Helpers.CreateAndShowNotification(
            $"<b>{TownOfUsColors.Pelican.ToTextColor()}{GetDescription()}</color></b>", Color.white,
            new Vector3(0f, 1f, -20f), spr: LilWindAssets.PelicanIcon);
        notif.AdjustNotification();
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if (Player && Player.Visible)
        {
            Player.Visible = false;
        }
    }

    public override void OnDeactivate()
    {
        base.OnDeactivate();
        Hide(false);

        if (!Player.AmOwner)
        {
            return;
        }

        SetOverlay(false);
        FollowCamera(Player);
    }

    private void Hide(bool hide)
    {
        if (!Player)
        {
            return;
        }

        Player.Visible = !hide && !Player.HasDied();
        if (Player.Collider)
        {
            Player.Collider.enabled = !hide;
        }
    }

    private void FollowCamera(PlayerControl who)
    {
        if (!who)
        {
            return;
        }

        if (HudManager.InstanceExists)
        {
            HudManager.Instance.PlayerCam.SetTarget(who);
        }

        try
        {
            if (Player.lightSource != null)
            {
                Player.lightSource.transform.SetParent(who.transform);
                Player.lightSource.Initialize(who.Collider.offset / 2f);
            }
        }
        catch
        {
            // The light source can be gone while the game is ending.
        }
    }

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
            _overlay.name = "PelicanBellyOverlay";
            _overlay.transform.localScale *= 10f;
        }

        var color = BellyColor;
        color.a = 0.35f;
        _overlay!.color = color;
        _overlay.gameObject.SetActive(true);
        _overlay.enabled = true;
    }
}
