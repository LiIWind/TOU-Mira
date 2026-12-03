using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class DecoyPlantButton : TownOfUsRoleButton<DecoyRole>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.DecoyPlant", "Plant");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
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
               !DecoyRole.HasActiveDecoy(local.PlayerId);
    }

    // The use and the cooldown are only spent once a body has been planted, not when the menu opens.
    public override void ClickHandler()
    {
        if (CanClick())
        {
            OnClick();
        }
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.NetTransform.Halt();

        var playerMenu = CustomPlayerMenu.Create();
        var material = PlayerControl.LocalPlayer.cosmetics.currentBodySprite.BodySprite.material;
        playerMenu.PhoneUI.GetChild(0).GetComponent<SpriteRenderer>().material = material;
        playerMenu.PhoneUI.GetChild(1).GetComponent<SpriteRenderer>().material = material;
        playerMenu.Begin(
            player => DecoyRole.CanImitate(player.PlayerId),
            player =>
            {
                playerMenu.ForceClose();
                if (player != null)
                {
                    Plant(player);
                }
            });

        foreach (var panel in playerMenu.potentialVictims)
        {
            panel.PlayerIcon.cosmetics.SetPhantomRoleAlpha(1f);

            // By default, players whose role has the same colour as the own one stand out.
            panel.NameText.color = Color.white;
        }
    }

    private void Plant(PlayerControl player)
    {
        // Things may have changed while the menu was open.
        var local = PlayerControl.LocalPlayer;
        if (local.HasDied() || MeetingHud.Instance || ExileController.Instance || DecoyRole.HasActiveDecoy(local.PlayerId) ||
            !DecoyRole.CanImitate(player.PlayerId) || local.HasModifier<DisabledModifier>(x => !x.CanUseAbilities))
        {
            return;
        }

        DecoyRole.RpcPlantDecoy(local, player.PlayerId, local.transform.position);
        SetTimer(Cooldown);
        if (LimitedUses)
        {
            UsesLeft--;
            Button?.SetUsesRemaining(UsesLeft);
        }
    }
}
