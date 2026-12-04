using MiraAPI.GameOptions;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class KamikazeDetonateButton : TownOfUsRoleButton<KamikazeRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.KamikazeDetonate", "Detonate");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => Math.Max(OptionGroupSingleton<KamikazeOptions>.Instance.DetonateCooldown, 0.01f);
    public override float InitialCooldown => Cooldown;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.KamikazeDetonateButton;

    public override bool CanUse()
    {
        return base.CanUse() && !PlayerControl.LocalPlayer.inVent && !PlayerControl.LocalPlayer.walkingToVent;
    }

    protected override void OnClick()
    {
        KamikazeRole.Detonate(PlayerControl.LocalPlayer);
    }
}
