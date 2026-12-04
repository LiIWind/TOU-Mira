using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class NoclipButton : TownOfUsRoleButton<NoclipRole>, IAftermathableButton
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.NoclipAbility", "Noclip");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<NoclipOptions>.Instance.NoclipCooldown + MapCooldown, 5f, 120f);
    public override float EffectDuration => OptionGroupSingleton<NoclipOptions>.Instance.NoclipDuration;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.NoclipButton;

    public void AftermathHandler()
    {
        ClickHandler();
    }

    public override bool CanUse()
    {
        return base.CanUse() && !PlayerControl.LocalPlayer.inVent && !PlayerControl.LocalPlayer.walkingToVent;
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.RpcAddModifier<NoclipModifier>();
    }
}
