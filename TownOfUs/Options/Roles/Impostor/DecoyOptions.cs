using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class DecoyOptions : AbstractRoleOptionGroup<DecoyRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Decoy", "Decoy");

    [ModdedNumberOption("TouOptionDecoySampleCooldown", 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")]
    public float SampleCooldown { get; set; } = 15f;

    [ModdedNumberOption("TouOptionDecoyPlantCooldown", 10f, 90f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")]
    public float PlantCooldown { get; set; } = 35f;

    [ModdedNumberOption("TouOptionDecoyDecoysPerGame", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float DecoysPerGame { get; set; } = 2f;

    [ModdedNumberOption("TouOptionDecoyDecoyLifetime", 0f, 120f, 5f, MiraNumberSuffixes.Seconds, "0")]
    public float DecoyLifetime { get; set; } = 0f;

    [ModdedToggleOption("TouOptionDecoyImpostorsSeeDecoyAsFake")]
    public bool ImpostorsSeeDecoyAsFake { get; set; } = true;

    [ModdedToggleOption("TouOptionDecoyDecoyCanBeReportedByImpostors")]
    public bool DecoyCanBeReportedByImpostors { get; set; } = false;
}
