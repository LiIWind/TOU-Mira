using MiraAPI.GameOptions;
using MiraAPI.Hud;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class DecoyPlantButton : TownOfUsRoleButton<DecoyRole>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.DecoyPlant", "Plant");
    public override BaseKeybind Keybind => Keybinds.TertiaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Decoy;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<DecoyOptions>.Instance.PlantCooldown + MapCooldown, 5f, 120f);
    public override int MaxUses => (int)OptionGroupSingleton<DecoyOptions>.Instance.DecoysPerGame;
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyImpAssets.PlantSprite : TouImpAssets.PlaceSprite;

    public override bool CanUse()
    {
        if (!base.CanUse())
        {
            return false;
        }

        var local = PlayerControl.LocalPlayer;
        return !local.inVent && !local.walkingToVent && !local.onLadder && !local.inMovingPlat &&
               CustomButtonSingleton<DecoySampleButton>.Instance.SampledId is { } sampledId &&
               DecoyRole.CanImitate(sampledId) &&
               !DecoyRole.HasActiveDecoy(local.PlayerId);
    }

    protected override void OnClick()
    {
        if (CustomButtonSingleton<DecoySampleButton>.Instance.SampledId is not { } sampledId)
        {
            return;
        }

        DecoyRole.RpcPlantDecoy(PlayerControl.LocalPlayer, sampledId, PlayerControl.LocalPlayer.transform.position);
    }
}
