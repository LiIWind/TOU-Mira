using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class NoclipOptions : AbstractRoleOptionGroup<NoclipRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Noclip", "Noclip");

    [ModdedNumberOption("TouOptionNoclipCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float NoclipCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionNoclipDuration", 5f, 20f, 1f, MiraNumberSuffixes.Seconds)]
    public float NoclipDuration { get; set; } = 10f;

    [ModdedToggleOption("TouOptionNoclipCanVent")]
    public bool CanVent { get; set; }
}
