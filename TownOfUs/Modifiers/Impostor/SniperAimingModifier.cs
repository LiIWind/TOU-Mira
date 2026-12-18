using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using Reactor.Utilities.Extensions;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Modifiers.Impostor;

/// <summary>
/// Only on the Sniper's own client: the Sniper stands still and a red line follows the mouse.
/// A left click (or the button again) fires; running out of time keeps the bullet.
/// </summary>
public sealed class SniperAimingModifier : TimedModifier
{
    // The click that pressed the button must not fire the shot straight away.
    private const float ClickGrace = 0.2f;

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.SniperAiming", "Aiming");
    public override float Duration => OptionGroupSingleton<SniperOptions>.Instance.AimDuration;
    public override bool AutoStart => true;
    public override bool HideOnUi => true;

    private LineRenderer? _line;
    private bool _fired;

    public override void OnActivate()
    {
        base.OnActivate();
        if (!Player.AmOwner)
        {
            return;
        }

        Player.NetTransform.Halt();
        _line = SniperRole.CreateLine("SniperAimLine", new Color(1f, 0.1f, 0.1f, 0.8f), 0.05f);
    }

    public override void Update()
    {
        base.Update();
        if (!Player.AmOwner || _fired)
        {
            return;
        }

        if (Player.HasDied() || MeetingHud.Instance || ExileController.Instance || Player.inVent || Disabled)
        {
            RemoveSelf();
            return;
        }

        var origin = Player.GetTruePosition();
        var aim = MouseWorld() - origin;
        if (aim.sqrMagnitude < 0.0001f)
        {
            aim = Vector2.right;
        }

        if (_line)
        {
            var end = origin + aim.normalized * SniperGeometry.ShotLength;
            _line!.SetPosition(0, new Vector3(origin.x, origin.y, -1f));
            _line.SetPosition(1, new Vector3(end.x, end.y, -1f));
        }

        if (Duration - TimeRemaining > ClickGrace && Input.GetMouseButtonDown(0))
        {
            Fire();
        }
    }

    // Swallowed by a Pelican, frozen or otherwise unable to use abilities.
    private bool Disabled => Player.killTimer > 0f || CustomButtonSingleton<SniperAimButton>.Instance.Timer > 0f ||
                             Player.HasModifier<DisabledModifier>(x => !x.CanUseAbilities);

    public void Fire()
    {
        if (_fired || !Player.AmOwner)
        {
            return;
        }

        if (Disabled)
        {
            RemoveSelf();
            return;
        }

        _fired = true;
        SniperRole.Fire(Player, MouseWorld());

        var button = CustomButtonSingleton<SniperAimButton>.Instance;
        button.SetTimer(button.Cooldown);
        Player.SetKillTimer(Player.GetKillCooldown());
        if (Player.Data.Role is SniperRole role)
        {
            button.SetUses(role.BulletsLeft);
        }

        RemoveSelf();
    }

    public override void OnTimerComplete()
    {
        if (!_fired && Player.AmOwner)
        {
            var button = CustomButtonSingleton<SniperAimButton>.Instance;
            button.SetTimer(button.Cooldown);
        }
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }

    public override void OnDeactivate()
    {
        base.OnDeactivate();
        if (_line)
        {
            _line!.gameObject.Destroy();
        }

        _line = null;
    }

    private static Vector2 MouseWorld()
    {
        var camera = Camera.main;
        return camera ? camera.ScreenToWorldPoint(Input.mousePosition) : PlayerControl.LocalPlayer.GetTruePosition();
    }
}
