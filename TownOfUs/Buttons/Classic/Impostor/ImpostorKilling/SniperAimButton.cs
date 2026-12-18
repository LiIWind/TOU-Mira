using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

/// <summary>First press starts aiming with the mouse, the second press fires. One use per bullet.</summary>
public sealed class SniperAimButton : TownOfUsRoleButton<SniperRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.SniperAim", "Aim");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;

    // Shared with the normal kill: a shot resets the kill button and a kill resets this one.
    public override float Cooldown => PlayerControl.LocalPlayer ? PlayerControl.LocalPlayer.GetKillCooldown() : 10f;

    public override int MaxUses => (int)OptionGroupSingleton<SniperOptions>.Instance.Bullets;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.SniperAimButton;

    private static bool Aiming =>
        PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.HasModifier<SniperAimingModifier>();

    // Uses and cooldown are handled by the aiming modifier: starting to aim costs nothing.
    public override void ClickHandler()
    {
        if (Aiming)
        {
            PlayerControl.LocalPlayer.GetModifier<SniperAimingModifier>()?.Fire();
            return;
        }

        if (!CanClick() || PlayerControl.LocalPlayer.inVent || PlayerControl.LocalPlayer.killTimer > 0f ||
            Role is not { BulletsLeft: > 0 })
        {
            return;
        }

        OnClick();
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.AddModifier<SniperAimingModifier>();
        TouAudio.PlaySound(LilWindAssets.SniperAimSound);
        OverrideName(MiraLocaleManager.Get("TownOfUsMira.Role.SniperFire", "Fire"));
    }

    public override void FixedUpdateHandler(PlayerControl playerControl)
    {
        base.FixedUpdateHandler(playerControl);

        var aiming = Aiming;
        if (aiming != _shownAiming)
        {
            _shownAiming = aiming;
            OverrideName(aiming ? MiraLocaleManager.Get("TownOfUsMira.Role.SniperFire", "Fire") : Name);
        }
    }

    private bool _shownAiming;
}
