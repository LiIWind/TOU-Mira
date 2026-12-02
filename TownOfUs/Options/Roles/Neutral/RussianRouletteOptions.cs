using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class RussianRouletteOptions : AbstractRoleOptionGroup<RussianRouletteRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.RussianRoulette", "Russian Roulette");

    [ModdedNumberOption("TouOptionRussianRoulettePullCooldown", 10f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")]
    public float PullCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionRussianRoulettePullsToWin", 3f, 10f, 1f, MiraNumberSuffixes.None, "0")]
    public float PullsToWin { get; set; } = 6f;

    [ModdedNumberOption("TouOptionRussianRouletteSelfDeathChance", 0f, 33f, 1f, MiraNumberSuffixes.Percent, "0")]
    public float SelfDeathChance { get; set; } = 17f;

    [ModdedNumberOption("TouOptionRussianRouletteTargetKillChanceStep", 5f, 33f, 1f, MiraNumberSuffixes.Percent, "0")]
    public float TargetKillChanceStep { get; set; } = 17f;

    [ModdedToggleOption("TouOptionRussianRouletteWinEndsGame")]
    public bool WinEndsGame { get; set; } = true;

    [ModdedToggleOption("TouOptionRussianRouletteGunshotAudibleNearby")]
    public bool GunshotAudibleNearby { get; set; } = true;

    [ModdedToggleOption("TouOptionRussianRouletteCanVent")]
    public bool CanVent { get; set; } = false;

    [ModdedToggleOption("TouOptionRussianRouletteShowCylinderAnimation")]
    public bool ShowCylinderAnimation { get; set; } = true;
}
