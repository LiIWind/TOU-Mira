using MiraAPI.Hud;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>Picks the next potion: Shield, Sight, Warp, Death.</summary>
public sealed class AlchemistSwapButton : TownOfUsRoleButton<AlchemistRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistSwap", "Change Potion");
    public override BaseKeybind Keybind => Keybinds.ModifierAction;
    public override Color TextOutlineColor => TownOfUsColors.Alchemist;
    public override float Cooldown => 0.0001f;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.AlchemistSwapButton;

    protected override void OnClick()
    {
        Role.Selected = AlchemistRecipes.Next(Role.Selected);
        CustomButtonSingleton<AlchemistBrewButton>.Instance.RefreshName();
        TouAudio.PlaySound(LilWindAssets.AlchemistSwapSound);
    }
}
