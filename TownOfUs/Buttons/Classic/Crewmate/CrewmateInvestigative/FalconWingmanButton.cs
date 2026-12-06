using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

public sealed class FalconWingmanButton : TownOfUsRoleButton<FalconRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.FalconWingman", "Wingman");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Falcon;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<FalconOptions>.Instance.WingmanCooldown + MapCooldown, 5f, 120f);
    public override float EffectDuration => OptionGroupSingleton<FalconOptions>.Instance.WingmanDuration;
    public override int MaxUses => (int)OptionGroupSingleton<FalconOptions>.Instance.MaxWingmans;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.FalconWingmanButton;

    public override bool CanUse()
    {
        return base.CanUse() && !FalconZoomModifier.VisionBlocked(PlayerControl.LocalPlayer) &&
               !PlayerControl.LocalPlayer.HasModifier<FalconZoomModifier>();
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.AddModifier<FalconZoomModifier>();
        TouAudio.PlaySound(LilWindAssets.FalconSound);
    }
}
