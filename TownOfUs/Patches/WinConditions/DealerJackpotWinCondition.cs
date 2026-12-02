using MiraAPI.GameEnd;
using TownOfUs.GameOver;
using TownOfUs.Interfaces;
using TownOfUs.Modules;

namespace TownOfUs.Patches.WinConditions;

/// <summary>
///     Win condition for the player who bet on green at the Dealer's wheel and hit it, whatever their role is.
/// </summary>
public sealed class DealerJackpotWinCondition : IWinCondition
{
    /// <summary>
    ///     Priority 4 - executes before neutral roles (5).
    /// </summary>
    public int Priority => 4;

    /// <summary>
    ///     Checks if somebody hit green.
    /// </summary>
    public bool IsMet(LogicGameFlowNormal gameFlow)
    {
        return DealerBets.JackpotWinnerId is { } winnerId && MiscUtils.PlayerById(winnerId)?.Data != null;
    }

    /// <summary>
    ///     Ends the game with that player as the winner.
    /// </summary>
    public void TriggerGameOver(LogicGameFlowNormal gameFlow)
    {
        var winner = MiscUtils.PlayerById(DealerBets.JackpotWinnerId!.Value)!;
        Error($"Game ended from a green win at the Dealer's wheel! ({winner.Data.PlayerName})");
        CustomGameOver.Trigger<DealerJackpotGameOver>([winner.Data]);
    }
}
