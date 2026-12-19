using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class ChronologistOptions : AbstractRoleOptionGroup<ChronologistRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Chronologist");

    [ModdedNumberOption("TouOptionChronologistHistorySeconds", 5f, 15f, 1f, MiraNumberSuffixes.Seconds)]
    public float HistorySeconds { get; set; } = 10f;

    [ModdedNumberOption("TouOptionChronologistReplayRadius", 2f, 5f, .5f, MiraNumberSuffixes.None)]
    public float ReplayRadius { get; set; } = 3.5f;

    [ModdedNumberOption("TouOptionChronologistReplayCooldown", 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ReplayCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionChronologistMaxUses", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxUses { get; set; } = 2f;
}
