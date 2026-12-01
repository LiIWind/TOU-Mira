using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class CorruptorOptions : AbstractRoleOptionGroup<CorruptorRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Corruptor", "Corruptor");

    [ModdedNumberOption("TouOptionCorruptorCorruptCooldown", 10f, 90f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")]
    public float CorruptCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionCorruptorMaxActiveCorruptions", 1f, 3f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxActiveCorruptions { get; set; } = 2f;

    [ModdedToggleOption("TouOptionCorruptorResetTaskProgress")]
    public bool ResetTaskProgress { get; set; } = true;

    [ModdedNumberOption("TouOptionCorruptorMarkDuration", 0f, 60f, 5f, MiraNumberSuffixes.Seconds, "0")]
    public float MarkDuration { get; set; } = 0f;

    [ModdedToggleOption("TouOptionCorruptorVictimIsNotified")]
    public bool VictimIsNotified { get; set; } = false;

    [ModdedToggleOption("TouOptionCorruptorCorruptionsPersistThroughMeetings")]
    public bool CorruptionsPersistThroughMeetings { get; set; } = false;
}
