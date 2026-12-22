using MiraAPI.GameEnd;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Modules;
using TownOfUs.Roles.Impostor;
using UnityEngine;
using Object = UnityEngine.Object;
using Reason = global::GameOverReason;

namespace TownOfUs.GameOver;

public sealed class SoloImpostorGameOver : CustomGameOver
{
    private NetworkedPlayerInfo? _winner;

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        if (!playerControl.IsHost() || winners is not [{ Role: SoloImpostorRole } winner])
        {
            return false;
        }

        _winner = winner;
        return true;
    }

    // Runs after MiraAPI has awarded wins to roles, ghosts and modifiers.
    public static void ApplyWinners()
    {
        var reason = EndGameResult.CachedGameOverReason;
        var winners = EndGameResult.CachedWinners;
        if (reason == GameOverReason<SoloImpostorGameOver>() && Instance is SoloImpostorGameOver { _winner: { } winner })
        {
            winners.Clear();
            winners.Add(new CachedPlayerData(winner));
        }
        else if (reason is Reason.ImpostorsByKill or Reason.ImpostorsBySabotage or
                 Reason.ImpostorsByVote or Reason.CrewmateDisconnect)
        {
            // A dead solo player can have the same ghost role as a regular impostor.
            var soloId = RoleId.GetType<SoloImpostorRole>();
            for (var i = winners.Count - 1; i >= 0; --i)
            {
                if (winners[i].RoleWhenAlive == soloId)
                {
                    winners.RemoveAt(i);
                }
            }
        }
    }

    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        var color = TownOfUsColors.Impostor;
        var winText = MiraLocaleManager.Get("SoloWin").Replace("<role>", MiraLocaleManager.Get("TownOfUsMira.Role.SoloImpostor"));
        GameHistory.WinningFaction = $"<color=#{color.ToHtmlStringRGBA()}>{winText}</color>";
        endGameManager.BackgroundBar.material.SetColor(ShaderID.Color, color);
        var text = Object.Instantiate(endGameManager.WinText);
        text.text = $"<size=4>{winText}!</size>";
        text.color = color;
        var pos = endGameManager.WinText.transform.localPosition;
        pos.y = 1.35f;
        text.transform.localScale = Vector3.one;
        text.transform.position = pos;
    }
}
