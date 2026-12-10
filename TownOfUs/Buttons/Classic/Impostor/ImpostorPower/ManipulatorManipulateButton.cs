using MiraAPI.GameOptions;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class ManipulatorManipulateButton : TownOfUsRoleButton<ManipulatorRole, PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.ManipulatorManipulate", "Manipulate");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;

    public override float Cooldown =>
        Math.Clamp(OptionGroupSingleton<ManipulatorOptions>.Instance.ManipulateCooldown + MapCooldown, 5f, 120f);

    public override LoadableAsset<Sprite> Sprite => LilWindAssets.ManipulateButton;

    public override bool CanUse()
    {
        return base.CanUse() && Role is { ActiveTargetId: ManipulatorRole.NoTarget };
    }

    protected override void OnClick()
    {
        if (Target == null || !ManipulatorRole.CanBeManipulated(Target))
        {
            return;
        }

        ManipulatorRole.RpcManipulate(PlayerControl.LocalPlayer, Target);

        // [user] Manipulating also puts the Manipulator's own kill on full cooldown.
        PlayerControl.LocalPlayer.SetKillTimer(PlayerControl.LocalPlayer.GetKillCooldown());
    }

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance, false, ManipulatorRole.CanBeManipulated);
    }
}
