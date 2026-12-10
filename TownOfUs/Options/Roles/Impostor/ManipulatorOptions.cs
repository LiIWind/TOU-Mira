using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class ManipulatorOptions : AbstractRoleOptionGroup<ManipulatorRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Manipulator", "Manipulator");

    [ModdedNumberOption("TouOptionManipulatorManipulateCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ManipulateCooldown { get; set; } = 30f;

    [ModdedNumberOption("TouOptionManipulatorManipulateDelay", 0f, 15f, 1f, MiraNumberSuffixes.Seconds)]
    public float ManipulateDelay { get; set; } = 5f;

    [ModdedNumberOption("TouOptionManipulatorKillTime", 5f, 60f, 5f, MiraNumberSuffixes.Seconds)]
    public float KillTime { get; set; } = 20f;

    [ModdedNumberOption("TouOptionManipulatorKillsUnlockAfter", 0f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float KillsUnlockAfter { get; set; } = 0f;
}
