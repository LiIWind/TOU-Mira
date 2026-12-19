using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class PortalmasterOptions : AbstractRoleOptionGroup<PortalmasterRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Portalmaster");

    [ModdedNumberOption("TouOptionPortalmasterPlacementDelay", .5f, 10f, .5f, MiraNumberSuffixes.Seconds)]
    public float PlacementDelay { get; set; } = 2f;

    [ModdedNumberOption("TouOptionPortalmasterRadius", .25f, .75f, .05f, MiraNumberSuffixes.None, "0.00")]
    public float Radius { get; set; } = .45f;

    [ModdedNumberOption("TouOptionPortalmasterImmunity", .5f, 5f, .5f, MiraNumberSuffixes.Seconds)]
    public float Immunity { get; set; } = 1.5f;

    [ModdedToggleOption("TouOptionPortalmasterCanVent")]
    public bool CanVent { get; set; } = true;
}
