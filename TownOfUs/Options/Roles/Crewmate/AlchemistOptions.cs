using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class AlchemistOptions : AbstractRoleOptionGroup<AlchemistRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Alchemist", "Alchemist");

    [ModdedNumberOption("TouOptionAlchemistBrewCooldown", 0f, 30f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float BrewCooldown { get; set; } = 10f;

    [ModdedNumberOption("TouOptionAlchemistSightDuration", 10f, 120f, 5f, MiraNumberSuffixes.Seconds)]
    public float SightDuration { get; set; } = 60f;

    [ModdedNumberOption("TouOptionAlchemistCollectCooldown", 0f, 30f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float CollectCooldown { get; set; } = 5f;

    [ModdedNumberOption("TouOptionAlchemistShieldCatalyst", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float ShieldCatalyst { get; set; } = 2f;

    [ModdedNumberOption("TouOptionAlchemistShieldDecay", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float ShieldDecay { get; set; } = 0f;

    [ModdedNumberOption("TouOptionAlchemistShieldEssence", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float ShieldEssence { get; set; } = 0f;

    [ModdedNumberOption("TouOptionAlchemistSightCatalyst", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float SightCatalyst { get; set; } = 1f;

    [ModdedNumberOption("TouOptionAlchemistSightDecay", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float SightDecay { get; set; } = 0f;

    [ModdedNumberOption("TouOptionAlchemistSightEssence", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float SightEssence { get; set; } = 1f;

    [ModdedNumberOption("TouOptionAlchemistWarpCatalyst", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float WarpCatalyst { get; set; } = 0f;

    [ModdedNumberOption("TouOptionAlchemistWarpDecay", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float WarpDecay { get; set; } = 1f;

    [ModdedNumberOption("TouOptionAlchemistWarpEssence", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float WarpEssence { get; set; } = 1f;

    [ModdedNumberOption("TouOptionAlchemistDeathCatalyst", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float DeathCatalyst { get; set; } = 1f;

    [ModdedNumberOption("TouOptionAlchemistDeathDecay", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float DeathDecay { get; set; } = 1f;

    [ModdedNumberOption("TouOptionAlchemistDeathEssence", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float DeathEssence { get; set; } = 0f;

    /// <summary>What a potion costs with the current settings.</summary>
    public AlchemistIngredients CostOf(AlchemistPotion potion)
    {
        return potion switch
        {
            AlchemistPotion.Shield => new AlchemistIngredients((int)ShieldCatalyst, (int)ShieldDecay, (int)ShieldEssence),
            AlchemistPotion.Sight => new AlchemistIngredients((int)SightCatalyst, (int)SightDecay, (int)SightEssence),
            AlchemistPotion.Warp => new AlchemistIngredients((int)WarpCatalyst, (int)WarpDecay, (int)WarpEssence),
            AlchemistPotion.Death => new AlchemistIngredients((int)DeathCatalyst, (int)DeathDecay, (int)DeathEssence),
            _ => AlchemistRecipes.Cost(potion),
        };
    }
}
