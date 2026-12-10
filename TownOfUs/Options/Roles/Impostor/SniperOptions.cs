using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class SniperOptions : AbstractRoleOptionGroup<SniperRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Sniper", "Sniper");

    [ModdedNumberOption("TouOptionSniperBullets", 1f, 10f, 1f, MiraNumberSuffixes.None, "0")]
    public float Bullets { get; set; } = 3f;

    [ModdedNumberOption("TouOptionSniperAimDuration", 2f, 10f, 0.5f, MiraNumberSuffixes.Seconds)]
    public float AimDuration { get; set; } = 5f;

    [ModdedNumberOption("TouOptionSniperSoundRange", 0f, 30f, 1f, MiraNumberSuffixes.None, "0")]
    public float SoundRange { get; set; } = 10f;

    [ModdedToggleOption("TouOptionSniperKillOnlyWhenEmpty")]
    public bool KillOnlyWhenEmpty { get; set; } = false;
}
