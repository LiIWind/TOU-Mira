using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class DrugDealerOptions : AbstractRoleOptionGroup<DrugDealerRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.DrugDealer", "Drug Dealer");

    [ModdedNumberOption("TouOptionDrugDealerDrugCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")]
    public float DrugCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionDrugDealerMaxDrugs", 0f, 15f, 1f, MiraNumberSuffixes.None, "0", true)]
    public float MaxDrugs { get; set; } = 0f;

    [ModdedNumberOption("TouOptionDrugDealerDrugDuration", 5f, 30f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")]
    public float DrugDuration { get; set; } = 10f;

    [ModdedNumberOption("TouOptionDrugDealerSpeedMultiplier", 1.1f, 2.5f, 0.1f, MiraNumberSuffixes.Multiplier, "0.0")]
    public float SpeedMultiplier { get; set; } = 1.5f;

    [ModdedNumberOption("TouOptionDrugDealerSlownessMultiplier", 0.2f, 0.9f, 0.1f, MiraNumberSuffixes.Multiplier, "0.0")]
    public float SlownessMultiplier { get; set; } = 0.5f;

    [ModdedNumberOption("TouOptionDrugDealerBlindnessVision", 0.1f, 0.9f, 0.1f, MiraNumberSuffixes.Multiplier, "0.0")]
    public float BlindnessVision { get; set; } = 0.3f;
}
