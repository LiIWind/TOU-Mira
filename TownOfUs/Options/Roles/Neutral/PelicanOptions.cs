using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class PelicanOptions : AbstractRoleOptionGroup<PelicanRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Pelican", "Pelican");

    [ModdedNumberOption("TouOptionPelicanSwallowCooldown", 2.5f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float SwallowCooldown { get; set; } = 17.5f;

    [ModdedNumberOption("TouOptionPelicanMaxSwallowed", 0f, 10f, 1f, MiraNumberSuffixes.None, "0", true)]
    public float MaxSwallowed { get; set; } = 0f;

    [ModdedToggleOption("TouOptionPelicanCanVent")]
    public bool CanVent { get; set; } = false;

    [ModdedToggleOption("TouOptionPelicanImpostorVision")]
    public bool ImpostorVision { get; set; } = true;
}
