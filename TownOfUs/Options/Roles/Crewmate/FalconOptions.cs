using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class FalconOptions : AbstractRoleOptionGroup<FalconRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Falcon", "Falcon");

    [ModdedNumberOption("TouOptionFalconWingmanCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float WingmanCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionFalconWingmanDuration", 2f, 15f, 1f, MiraNumberSuffixes.Seconds)]
    public float WingmanDuration { get; set; } = 7f;

    [ModdedNumberOption("TouOptionFalconMaxWingmans", 1f, 15f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxWingmans { get; set; } = 5f;

    // Camera size, the game's own is 3.
    [ModdedNumberOption("TouOptionFalconWingmanRange", 4f, 6f, 1f, MiraNumberSuffixes.None, "0")]
    public float WingmanRange { get; set; } = 5f;
}
