using MiraAPI.GameEnd;
using Reactor.Utilities.Extensions;
using TownOfUs.Modules;
using MiraAPI.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.GameOver;

/// <summary>
/// A single player, of any role, won by hitting green at the Dealer's wheel.
/// </summary>
public sealed class DealerJackpotGameOver : CustomGameOver
{
    private string _winnerName = string.Empty;

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        if (winners is not [{ } winner] || winner.PlayerId != DealerBets.JackpotWinnerId)
        {
            return false;
        }

        _winnerName = winner.PlayerName;
        return true;
    }

    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        endGameManager.BackgroundBar.material.SetColor(ShaderID.Color, TownOfUsColors.Dealer);

        var winText = MiraLocaleManager.Get("TownOfUsMira.Role.DealerJackpotWin").Replace("<player>", _winnerName);
        var text = Object.Instantiate(endGameManager.WinText);
        text.text = $"<size=4>{winText}!</size>";
        text.color = TownOfUsColors.Dealer;
        GameHistory.WinningFaction = $"<color=#{TownOfUsColors.Dealer.ToHtmlStringRGBA()}>{winText}</color>";

        var pos = endGameManager.WinText.transform.localPosition;
        pos.y = 1.5f;
        pos += Vector3.down * 0.15f;
        text.transform.localScale = new Vector3(1f, 1f, 1f);
        text.transform.position = pos;
    }
}
