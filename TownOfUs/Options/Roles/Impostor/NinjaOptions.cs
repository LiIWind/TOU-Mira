using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class NinjaOptions : AbstractRoleOptionGroup<NinjaRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Ninja", "Ninja");

    [ModdedNumberOption("TouOptionNinjaMarkCooldown", 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float MarkCooldown { get; set; } = 10f;

    [ModdedToggleOption("TouOptionNinjaPlayersTeleportToNinja")]
    public bool PlayersTeleportToNinja { get; set; } = false;

    [ModdedToggleOption("TouOptionNinjaCanVent")]
    public bool CanVent { get; set; } = true;
}
