using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Events.Crewmate;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>Look through the watched player's eyes for a few seconds, from anywhere on the map.</summary>
public sealed class LookoutViewButton : TownOfUsRoleButton<LookoutRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.LookoutView", "View");
    public override BaseKeybind Keybind => Keybinds.TertiaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Lookout;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<LookoutOptions>.Instance.ViewCooldown + MapCooldown, 1f, 120f);
    public override float EffectDuration => OptionGroupSingleton<LookoutOptions>.Instance.ViewDuration;
    public override LoadableAsset<Sprite> Sprite => TouCrewAssets.GazeSprite;

    private static PlayerControl? WatchedTarget =>
        ModifierUtils.GetPlayersWithModifier<LookoutWatchedModifier>(x => x.Lookout.AmOwner)
            .FirstOrDefault(x => !x.HasDied() && !x.Data.Disconnected);

    public override bool CanUse()
    {
        return base.CanUse() && WatchedTarget != null && !PlayerControl.LocalPlayer.inVent &&
               !PlayerControl.LocalPlayer.HasModifier<LookoutViewingModifier>();
    }

    protected override void OnClick()
    {
        var target = WatchedTarget;
        if (target == null || VeteranEvents.BlockRemoteAbility(target))
        {
            return;
        }

        PlayerControl.LocalPlayer.AddModifier<LookoutViewingModifier>(target);
    }

    public override void OnEffectEnd()
    {
        base.OnEffectEnd();
        PlayerControl.LocalPlayer.RemoveModifier<LookoutViewingModifier>();
    }
}
