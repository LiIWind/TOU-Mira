using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

public sealed class DrugDealerDrugButton : TownOfUsRoleButton<DrugDealerRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealerDrug", "Drug");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.DrugDealer;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<DrugDealerOptions>.Instance.DrugCooldown + MapCooldown, 5f, 120f);
    public override bool ZeroIsInfinite { get; set; } = true;
    public override int MaxUses => (int)OptionGroupSingleton<DrugDealerOptions>.Instance.MaxDrugs;
    public override LoadableAsset<Sprite> Sprite => TouCrewAssets.RoleblockSprite;

    // The use and the cooldown are only spent once a player has been chosen, not when the menu opens.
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
            DrugDealerRole.CanDrug,
            player =>
            {
                playerMenu.ForceClose();
                if (player != null)
                {
                    GiveDrug(player);
                }
            });

        foreach (var panel in playerMenu.potentialVictims)
        {
            panel.PlayerIcon.cosmetics.SetPhantomRoleAlpha(1f);

            // By default, players whose role has the same colour as the own one stand out.
            panel.NameText.color = Color.white;
        }
    }

    private void GiveDrug(PlayerControl player)
    {
        // Things may have changed while the menu was open.
        var local = PlayerControl.LocalPlayer;
        if (local.HasDied() || MeetingHud.Instance || ExileController.Instance || !DrugDealerRole.CanDrug(player) ||
            local.HasModifier<DisabledModifier>(x => !x.CanUseAbilities))
        {
            return;
        }

        DrugDealerRole.RpcGiveDrug(local, player.PlayerId, (int)CustomButtonSingleton<DrugDealerSwapButton>.Instance.SelectedDrug);
        SetTimer(Cooldown);
        if (LimitedUses)
        {
            SetUses(UsesLeft - 1);
        }
    }
}
