using MiraAPI.GameOptions;
using MiraAPI.Hud;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class IcenbergBlizzardButton : TownOfUsRoleButton<IcenbergRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.IcenbergBlizzard", "Blizzard");
    public override BaseKeybind Keybind => Keybinds.TertiaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Icenberg;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<IcenbergOptions>.Instance.FreezeCooldown + MapCooldown, 5f, 120f);
    public override int MaxUses => 1;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.IcenbergBlizzardButton;
    public override ButtonLocation Location => ButtonLocation.BottomRight;
    public override bool ShouldPauseInVent => false;

    public override bool Enabled(RoleBehaviour? role)
    {
        return base.Enabled(role) && OptionGroupSingleton<IcenbergOptions>.Instance.BlizzardEnabled;
    }

    public override bool CanUse()
    {
        return base.CanUse() && Role is { BlizzardUsed: false };
    }

    protected override void OnClick()
    {
        IcenbergRole.RpcBlizzard(PlayerControl.LocalPlayer);
        IcenbergFreezeButton.StartSharedCooldown();
    }
}
