using MiraAPI.Hud;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

/// <summary>
/// Teleports to the marked player from anywhere on the map and kills them.
/// Its timer is the player's own kill timer, so a normal kill puts Strike on cooldown and a strike puts the kill on cooldown.
/// </summary>
public sealed class NinjaStrikeButton : TownOfUsKillRoleButton<NinjaRole, PlayerControl>, IKillButton,
    IDiseaseableButton
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.NinjaStrike", "Strike");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => PlayerControl.LocalPlayer ? PlayerControl.LocalPlayer.GetKillCooldown() : 10f;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.NinjaStrikeButton;

    public void SetDiseasedTimer(float multiplier)
    {
        SetTimer(Cooldown * multiplier);
    }

    public override bool Enabled(RoleBehaviour? role)
    {
        return base.Enabled(role) && Role is not { Marked: null };
    }

    public override PlayerControl? GetTarget()
    {
        return Role?.Marked;
    }

    public override bool IsTargetValid(PlayerControl? target)
    {
        return base.IsTargetValid(target) && NinjaRole.CanStrike(PlayerControl.LocalPlayer, target);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        Timer = playerControl.killTimer;
    }

    // The marked player can be anywhere on the map: no outline on them.
    public override void SetOutline(bool active)
    {
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            return;
        }

        var ninja = PlayerControl.LocalPlayer;
        NinjaRole.Strike(ninja, Target);
        TouAudio.PlaySound(LilWindAssets.NinjaSound);
        // Even when a shield stops the kill, the strike costs a full kill cooldown.
        ninja.SetKillTimer(ninja.GetKillCooldown());
        Role.Clear();
    }
}
