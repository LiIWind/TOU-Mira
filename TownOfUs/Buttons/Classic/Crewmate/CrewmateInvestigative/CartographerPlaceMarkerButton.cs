using MiraAPI.GameOptions;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

public sealed class CartographerPlaceMarkerButton : TownOfUsRoleButton<CartographerRole>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.CartographerPlaceMarker", "Mark");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Cartographer;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<CartographerOptions>.Instance.MarkerCooldown + MapCooldown, 5f, 120f);
    public override int MaxUses => (int)OptionGroupSingleton<CartographerOptions>.Instance.MarkersPerRound;
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyCrewAssets.TrapSprite : TouCrewAssets.TrapSprite;

    protected override void OnClick()
    {
        var role = PlayerControl.LocalPlayer.GetRole<CartographerRole>();
        if (role == null)
        {
            return;
        }

        role.AddMarker(PlayerControl.LocalPlayer.transform.position);
        TouAudio.PlaySound(TouAudio.TrapperPlaceSound);
    }
}
