using MiraAPI.Modifiers;
using MiraAPI.Networking;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

/// <summary>
/// Shown to the manipulated player once they have to kill. Any kill frees them (see ManipulatorEvents).
/// </summary>
public sealed class ManipulatedKillButton : TownOfUsTargetButton<PlayerControl>, IKillButton
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.ManipulatedKill", "Kill");
    public override BaseKeybind Keybind => Keybinds.ModifierAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => 0.001f;
    public override float InitialCooldown => 0.001f;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.ManipulatedKillButton;
    public override bool ShouldPauseInVent => false;

    public override bool Enabled(RoleBehaviour? role)
    {
        return PlayerControl.LocalPlayer && !PlayerControl.LocalPlayer.HasDied() &&
               PlayerControl.LocalPlayer.TryGetModifier<ManipulatedModifier>(out var manipulated) &&
               manipulated.KillPhase;
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            return;
        }

        PlayerControl.LocalPlayer.RpcCustomMurder(Target, MeetingCheck.OutsideMeeting);
    }

    public override void SetOutline(bool active)
    {
        Target?.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(TownOfUsColors.Impostor));
    }

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance,
            predicate: x => !SchrodingerCatRole.IsAlliedWith(x, PlayerControl.LocalPlayer));
    }
}
