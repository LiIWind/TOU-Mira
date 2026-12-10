using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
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
}
