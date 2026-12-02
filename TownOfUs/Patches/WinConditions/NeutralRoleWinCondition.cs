using MiraAPI.GameEnd;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using TownOfUs.GameOver;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Game.Alliance;
using TownOfUs.Roles;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Patches.WinConditions;

/// <summary>
///     Win condition for neutral roles.
///     Checks all neutral roles and triggers game over for the first one that meets its win condition.
///     Handles special case where Jester/Executioner/Doomsayer/Anarchist/Russian Roulette with Lover modifier should trigger Lovers win instead.
/// </summary>
public sealed class NeutralRoleWinCondition : IWinCondition
{
    /// <summary>
    ///     Priority 5 - executes before lovers (10) and crew/impostor.
    /// </summary>
    public int Priority => 5;

    /// <summary>
    ///     Checks if any neutral role win condition is met.
    /// </summary>
    public bool IsMet(LogicGameFlowNormal gameFlow)
    {
        return CustomRoleUtils.GetActiveRolesOfTeam(ModdedRoleTeams.Custom)
            .OrderBy(x => x.GetRoleAlignment())
            .Any(x => x is ITownOfUsRole r && r.WinConditionMet());
    }

    /// <summary>
    ///     Triggers the neutral game over, or lovers game over if applicable.
    /// </summary>
    public void TriggerGameOver(LogicGameFlowNormal gameFlow)
    {
        var winner = CustomRoleUtils.GetActiveRolesOfTeam(ModdedRoleTeams.Custom)
            .OrderBy(x => x.GetRoleAlignment())
            .FirstOrDefault(x => x is ITownOfUsRole r && r.WinConditionMet());

        if (winner == null)
        {
            return;
        }

        // Lovers + Neutral Evil combo fix
        // If the winner is Jester, Executioner, Doomsayer, Anarchist or Russian Roulette and has Lover modifier,
        // check if we should trigger Lovers win instead
        if (winner is JesterRole or ExecutionerRole or DoomsayerRole or AnarchistRole or RussianRouletteRole &&
            winner.Player != null && winner.Player.HasModifier<LoverModifier>())
        {
            var loverWinners = ModifierUtils.GetActiveModifiers<LoverModifier>()
                .Where(x => x.Player != null && x.Player.Data != null && x.Player.HasModifier<LoverModifier>())
                .Select(x => x.Player!.Data)
                .Distinct()
                .ToArray();

            if (loverWinners.Length >= 2)
            {
                Error($"Game ended from Lovers win caused by a Neutral Evil!");
                CustomGameOver.Trigger<LoverGameOver>(loverWinners);
                return;
            }
        }

        if (winner.Player != null)
        {
            Error($"Game ended from {winner.GetRoleName()} win! ({winner.Player.Data.PlayerName})");
            CustomGameOver.Trigger<NeutralGameOver>([winner.Player.Data]);
        }
    }
}