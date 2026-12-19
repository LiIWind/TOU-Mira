using MiraAPI.GameOptions;
using TownOfUs.Modules.Portals;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class PortalPlaceButton : TownOfUsRoleButton<PortalmasterRole>
{
    public override string Name => MiraLocaleManager.Get(PortalRuntime.LocalStage == PortalRules.Stage.OnlyA
        ? "TownOfUsMira.Role.PortalmasterPlaceB" : "TownOfUsMira.Role.PortalmasterPlaceA");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => OptionGroupSingleton<PortalmasterOptions>.Instance.PlacementDelay;
    public override float InitialCooldown => 5f;
    public override LoadableAsset<Sprite> Sprite => TouImpAssets.MarkSprite;

    public override bool Enabled(RoleBehaviour? role) =>
        base.Enabled(role) && PortalRuntime.LocalStage != PortalRules.Stage.Linked;

    public override bool CanUse() => base.CanUse() && PortalRuntime.CanRequest();

    public override void ClickHandler()
    {
        if (CanClick() && PortalRuntime.BeginRequest()) OnClick();
    }

    protected override void OnClick() => PortalRuntime.SendRequest();

    internal void RefreshPlacement()
    {
        Button?.OverrideText(Name);
        SetActive(PortalRuntime.LocalStage != PortalRules.Stage.Linked, Role);
        SetTimer(PortalRuntime.LocalStage == PortalRules.Stage.Empty ? InitialCooldown : Cooldown);
    }
}
