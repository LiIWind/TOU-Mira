using MiraAPI.GameOptions;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Modules;

/// <summary>
/// The result of a single Russian Roulette trigger pull.
/// </summary>
public enum RouletteOutcome : byte
{
    Blank,
    KillTarget,
    Suicide
}

/// <summary>
/// Pure functions of the Russian Roulette options. <c>pullNumber</c> is <c>PullsSurvived + 1</c>.
/// </summary>
public static class RouletteOdds
{
    /// <summary>
    /// Chance (0-1) that the Russian Roulette dies on any pull.
    /// </summary>
    public static float SelfChance()
    {
        return Mathf.Clamp01(OptionGroupSingleton<RussianRouletteOptions>.Instance.SelfDeathChance / 100f);
    }

    /// <summary>
    /// Chance (0-1) that the pull kills the target.
    /// </summary>
    public static float TargetChance(int pullNumber)
    {
        var step = OptionGroupSingleton<RussianRouletteOptions>.Instance.TargetKillChanceStep / 100f;
        return Mathf.Max(0f, Mathf.Min(pullNumber * step, 1f - SelfChance()));
    }

    /// <summary>
    /// Rolls the outcome of a pull. Called by the owner only; the result is applied and synced afterwards.
    /// </summary>
    public static RouletteOutcome Roll(int pullNumber)
    {
        var self = SelfChance();
        var target = TargetChance(pullNumber);
        var r = UnityEngine.Random.value;

        if (r < self)
        {
            return RouletteOutcome.Suicide;
        }

        return r < self + target ? RouletteOutcome.KillTarget : RouletteOutcome.Blank;
    }

    /// <summary>
    /// Number of suicide bullets shown in the cylinder (visual only): none at 0%, two at 33%.
    /// </summary>
    public static int SuicideBullets()
    {
        return Math.Clamp((int)Math.Round(SelfChance() * 6f, MidpointRounding.AwayFromZero), 0, 5);
    }

    /// <summary>
    /// Number of killing bullets shown in the cylinder (visual only).
    /// </summary>
    public static int KillBullets(int pullNumber)
    {
        return Math.Clamp((int)Math.Round(TargetChance(pullNumber) * 6f, MidpointRounding.AwayFromZero), 1, 5);
    }
}
