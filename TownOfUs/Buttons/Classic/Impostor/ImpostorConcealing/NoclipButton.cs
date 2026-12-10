using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modules.ControlSystem;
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
        // Not while someone else moves the Noclip: their movement would not stop at the walls when it ends.
        var local = PlayerControl.LocalPlayer;
        return base.CanUse() && !local.inVent && !local.walkingToVent &&
               !PuppeteerControlState.IsControlled(local.PlayerId, out _) &&
               !ParasiteControlState.IsControlled(local.PlayerId, out _);
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.RpcAddModifier<NoclipModifier>();
    }
}
