using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class LooperOptions : AbstractRoleOptionGroup<LooperRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Looper", "Looper");

    [ModdedNumberOption("TouOptionLooperKillCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float KillCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionLooperWindowSeconds", 2f, 15f, 0.5f, MiraNumberSuffixes.Seconds)]
    public float WindowSeconds { get; set; } = 8f;

    [ModdedNumberOption("TouOptionLooperMaxSaves", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxSaves { get; set; } = 2f;

    [ModdedNumberOption("TouOptionLooperSaveCooldown", 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float SaveCooldown { get; set; } = 25f;
}
