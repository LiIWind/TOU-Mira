using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class IcenbergOptions : AbstractRoleOptionGroup<IcenbergRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Icenberg", "Icenberg");

    [ModdedNumberOption("TouOptionIcenbergKillCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float KillCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionIcenbergFreezeCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float FreezeCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionIcenbergFreezeDuration", 1f, 15f, 0.5f, MiraNumberSuffixes.Seconds)]
    public float FreezeDuration { get; set; } = 7f;

    [ModdedToggleOption("TouOptionIcenbergBlizzard")]
    public bool BlizzardEnabled { get; set; } = true;

    [ModdedToggleOption("TouOptionIcenbergCanVent")]
    public bool CanVent { get; set; } = true;

    [ModdedToggleOption("TouOptionIcenbergImpostorVision")]
    public bool ImpostorVision { get; set; } = true;
}
