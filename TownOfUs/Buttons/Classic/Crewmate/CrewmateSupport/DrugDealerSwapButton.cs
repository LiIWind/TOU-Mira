using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>
/// Shows the substance that <see cref="DrugDealerDrugButton"/> gives. A click changes it to the next one.
/// </summary>
public sealed class DrugDealerSwapButton : TownOfUsRoleButton<DrugDealerRole>
{
    public override string Name => DrugDealerRole.GetDrugName(SelectedDrug);
    public override BaseKeybind Keybind => Keybinds.PrimaryAction;
    public override Color TextOutlineColor => TownOfUsColors.DrugDealer;
    public override float Cooldown => 0.0001f;
    public override float InitialCooldown => 0.0001f;
    public override LoadableAsset<Sprite> Sprite => TouCrewAssets.SpillSprite;

    public DrugType SelectedDrug { get; private set; }

    public override void CreateButton(Transform parent)
    {
        // Not the choice from the last game.
        SelectedDrug = default;
        base.CreateButton(parent);
    }

    protected override void OnClick()
    {
        SelectedDrug = (DrugType)(((int)SelectedDrug + 1) % Enum.GetValues<DrugType>().Length);
        OverrideName(Name);
    }
}
