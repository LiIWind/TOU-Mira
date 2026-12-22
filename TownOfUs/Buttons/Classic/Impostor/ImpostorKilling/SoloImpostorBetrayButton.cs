using MiraAPI.Modifiers;
using MiraAPI.Networking;
using TownOfUs.Modifiers;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class SoloImpostorBetrayButton : TownOfUsKillRoleButton<SoloImpostorRole, PlayerControl>, IKillButton
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.SoloImpostorBetray");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.SoloImpostorBetrayButton;
    // MiraAPI uses Cooldown as the divisor for the fill. The actual timer can still be zero.
    public override float Cooldown => PlayerControl.LocalPlayer ? Math.Max(0.001f, PlayerControl.LocalPlayer.GetKillCooldown()) : 10f;

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance, predicate: target =>
            target.IsImpostor() && !target.inVent && !target.inMovingPlat && !target.IsInTargetingAnimState() &&
            !target.HasModifier<DisabledModifier>(mod => !mod.CanBeInteractedWith));
    }

    // Both actions use the vanilla timer, including time added by Diseased and time spent in vents.
    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        Timer = playerControl.killTimer;
    }

    public override bool CanClick()
    {
        return PlayerControl.LocalPlayer.killTimer <= 0f && base.CanClick();
    }

    protected override void OnClick()
    {
        if (Target != null)
        {
            PlayerControl.LocalPlayer.RpcCustomMurder(Target, MeetingCheck.OutsideMeeting);
        }
    }
}
