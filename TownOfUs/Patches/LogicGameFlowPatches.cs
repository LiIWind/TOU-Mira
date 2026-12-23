using AmongUs.Data;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.GameModes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.GameOver;
using TownOfUs.Modifiers.Game;
using TownOfUs.Modules.Components;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Patches;

[HarmonyPatch]
public static class LogicGameFlowPatches
{
    public static bool CheckEndGameViaTasks(LogicGameFlowNormal instance)
    {
        GameData.Instance.RecomputeTaskCounts();

        if (GameData.Instance.TotalTasks > 0 && GameData.Instance.TotalTasks <= GameData.Instance.CompletedTasks)
        {
            Error($"Game ended from Tasks Completed!");
            instance.Manager.RpcEndGame(GameOverReason.CrewmatesByTask, false);

            return true;
        }

        return false;
    }

    public static bool CheckEndGameViaTimeLimit(LogicGameFlowNormal instance)
    {
        if (OptionGroupSingleton<GameTimerOptions>.Instance.GameTimerEnabled && GameTimerPatch.TriggerEndGame)
        {
            GameTimerType timeType = OptionGroupSingleton<GameTimerOptions>.Instance.TimerEndOption;
            if (timeType is GameTimerType.Impostors)
            {
                Error($"Game ended from Game Timer for Impostors!");
                EndImpostorSabotage(instance, critical: false);
            }
            else
            {
                var randomPlayer = PlayerControl.AllPlayerControls.Where(x =>
                    !x.Data.Role.DidWin(CustomGameOver.GameOverReason<DrawGameOver>()) &&
                    !x.HasModifier<GameModifier>(x => x.DidWin(CustomGameOver.GameOverReason<DrawGameOver>()) == true)).Random();
                CustomGameOver.Trigger<DrawGameOver>([
                    randomPlayer != null ? randomPlayer.Data : PlayerControl.LocalPlayer.Data
                ]);
                Error($"Game ended from Game Timer for a draw!");
            }

            GameTimerPatch.TriggerEndGame = false;
            return true;
        }

        return false;
    }

    public static bool CheckEndGameViaHexBomb(LogicGameFlowNormal instance)
    {
        if (HexBombSabotageSystem.BombFinished && SpellslingerRole.EveryoneHexed() && CustomRoleUtils.GetActiveRolesOfType<SpellslingerRole>().Any())
        {
            Error($"Game ended from Hex Bomb!");
            EndImpostorSabotage(instance, critical: false);
            return true;
        }
        return false;
    }

    private static void EndImpostorSabotage(LogicGameFlowNormal instance, bool critical)
    {
        var (opponents, impostors) = GetPlayerCounts(out var solo);
        if (SoloImpostorWinRules.Evaluate(opponents, impostors, solo != null, sabotage: true) == SoloImpostorWinRules.Result.Solo)
        {
            CustomGameOver.Trigger<SoloImpostorGameOver>([solo!.Data]);
        }
        else if (critical)
        {
            instance.EndGameForSabotage();
        }
        else
        {
            instance.Manager.RpcEndGame(GameOverReason.ImpostorsBySabotage, false);
        }
    }

    [HarmonyPatch(typeof(GameData), nameof(GameData.RecomputeTaskCounts))]
    [HarmonyPrefix]
    private static bool RecomputeTasksPatch(GameData __instance)
    {
        if (MiscUtils.CurrentGamemode() is TouGamemode.HideAndSeek or TouGamemode.Other)
        {
            return true;
        }

        if (__instance == null || GameOptionsManager.Instance == null || !GameManager.Instance)
        {
            return true;
        }

        var ghostsDoTasks = false;
        try
        {
            ghostsDoTasks = GameOptionsManager.Instance.currentNormalGameOptions != null &&
                            GameOptionsManager.Instance.currentNormalGameOptions.GhostsDoTasks;
        }
        catch
        {
            // ignored
        }

        __instance.TotalTasks = 0;
        __instance.CompletedTasks = 0;
        for (var i = 0; i < __instance.AllPlayers.Count; i++)
        {
            var playerInfo = __instance.AllPlayers.ToArray()[i];
            if (playerInfo == null || playerInfo.Disconnected || playerInfo.Tasks == null)
            {
                continue;
            }

            var player = playerInfo.Object;
            if (player == null || !player || player.Data == null)
            {
                continue;
            }

            if (!player.TryGetComponent<ModifierComponent>(out _))
            {
                continue;
            }

            bool tasksCountTowardProgress;
            try
            {
                tasksCountTowardProgress = player.Data.Role != null && player.Data.Role.TasksCountTowardProgress;
            }
            catch
            {
                tasksCountTowardProgress = true;
            }

            var excludedByAlliance = false;
            try
            {
                excludedByAlliance = player.HasModifier<AllianceGameModifier>(allyMod => !allyMod.DoesTasks);
            }
            catch
            {
                excludedByAlliance = false;
            }

            if ((!playerInfo.IsDead || ghostsDoTasks) &&
                !player.IsImpostor() &&
                !(excludedByAlliance || !tasksCountTowardProgress))
            {
                for (var j = 0; j < playerInfo.Tasks.Count; j++)
                {
                    __instance.TotalTasks++;
                    var task = playerInfo.Tasks.ToArray()[j];
                    if (task != null && task.Complete)
                    {
                        __instance.CompletedTasks++;
                    }
                }
            }
        }

        if (__instance.TotalTasks == 0)
        {
            __instance.TotalTasks =
                1; // This results in avoiding unfair task wins by essentially defaulting to 0/1 which can never lead to a win
        }

        return false;
    }

    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static bool CheckEndCriteriaPatch(LogicGameFlowNormal __instance)
    {
        if (OptionGroupSingleton<HostSpecificOptions>.Instance.MultiplayerFreeplay)
        {
            return false;
        }

        if (OptionGroupSingleton<HostSpecificOptions>.Instance.NoGameEnd && TownOfUsPlugin.IsDevBuild)
        {
            return false;
        }

        if (TutorialManager.InstanceExists)
        {
            return true;
        }

        if (!AmongUsClient.Instance.AmHost)
        {
            return false;
        }

        if (!GameData.Instance)
        {
            return false;
        }

        if (!CustomGameModeManager.IsClassic())
        {
            return true;
        }

        if (CustomGameModeManager.ActiveMode != null)
        {
            CustomGameModeManager.ActiveMode.CheckGameEnd(out var runOriginal, __instance);

            if (!runOriginal)
            {
                return false;
            }
        }

        // Prevents game end on exile screen
        if (ExileController.Instance)
        {
            return false;
        }

        if (ShipStatus.Instance.Systems.ContainsKey(SystemTypes.LifeSupp))
        {
            var lifeSuppSystemType = ShipStatus.Instance.Systems[SystemTypes.LifeSupp].Cast<LifeSuppSystemType>();
            if (lifeSuppSystemType is { Countdown: < 0f })
            {
                Error($"Game ended from Sabotage!");
                EndImpostorSabotage(__instance, critical: true);
                lifeSuppSystemType.Countdown = 10000f;

                return false;
            }
        }

        foreach (var systemType2 in ShipStatus.Instance.Systems.Values)
        {
            var sabo = systemType2.TryCast<ICriticalSabotage>();
            if (sabo == null)
            {
                continue;
            }

            if (sabo.Countdown < 0f)
            {
                Error($"Game ended from Sabotage!");
                EndImpostorSabotage(__instance, critical: true);
                sabo.ClearSabotage();
                return false;
            }
        }

        if (CheckEndGameViaHexBomb(__instance))
        {
            return false;
        }

        if (CheckEndGameViaTasks(__instance))
        {
            return false;
        }

        if (CheckEndGameViaTimeLimit(__instance))
        {
            return false;
        }

        if (HudManagerHelper.Instance.DeathTimer > 0)
        {
            return false;
        }

        if (AltruistRole.IsReviveInProgress)
        {
            return false;
        }

        // Check all registered win conditions (neutral roles, lovers, etc.)
        // This allows extension mods to add their own win conditions
        if (!ExileController.Instance && WinConditionRegistry.TryEvaluate(__instance))
        {
            return false;
        }

        // Prevents game end when all impostors are dead but there are neutral killers alive, or when roles like doom are present.
        if (MiscUtils.NKillersAliveCount > 0 ||
            (MiscUtils.ImpAliveCount > 0 && MiscUtils.CrewKillersAliveCount > 0) ||
            (MiscUtils.GameHaltersAliveCount > 0 && Helpers.GetAlivePlayers().Count > 1))
        {
            return false;
        }

        // Causes the game to draw in extreme scenarios
        if (MiscUtils.GetImpactfulLivingPlayers().Count <= 0)
        {
            Error($"Game ended from a game draw!");
            var randomPlayer = PlayerControl.AllPlayerControls.Where(x =>
                x && x.Data && !x.Data.Disconnected && x.Data.Role &&
                !x.Data.Role.DidWin(CustomGameOver.GameOverReason<DrawGameOver>()) &&
                !x.HasModifier<GameModifier>(y => y.DidWin(CustomGameOver.GameOverReason<DrawGameOver>()) == true)).Random();
            CustomGameOver.Trigger<DrawGameOver>([
                randomPlayer != null ? randomPlayer.Data : PlayerControl.LocalPlayer.Data
            ]);
            return false;
        }

        var (opponents, impostors) = GetPlayerCounts(out var solo);
        var result = SoloImpostorWinRules.Evaluate(opponents, impostors, solo != null);
        if (result == SoloImpostorWinRules.Result.Solo)
        {
            CustomGameOver.Trigger<SoloImpostorGameOver>([solo!.Data]);
        }
        else if (result == SoloImpostorWinRules.Result.Crew)
        {
            Error($"Game ended from votes for Crewmates!");
            GameOverReason endReason = GameOverReason.CrewmatesByVote;
            __instance.Manager.RpcEndGame(endReason, !DataManager.Player.Ads.HasPurchasedAdRemoval);
        }
        else if (result == SoloImpostorWinRules.Result.Impostors)
        {
            GameOverReason endReason2;
            switch (GameData.LastDeathReason)
            {
                case DeathReason.Exile:
                    endReason2 = GameOverReason.ImpostorsByVote;
                    Error($"Game ended from voting Crewmates for Impostors!");
                    break;
                case DeathReason.Kill:
                    endReason2 = GameOverReason.ImpostorsByKill;
                    Error($"Game ended from killing Crewmates for Impostors!");
                    break;
                default:
                    endReason2 = GameOverReason.CrewmateDisconnect;
                    Error($"Game ended from disconnected Crewmates for Impostors!");
                    break;
            }
            __instance.Manager.RpcEndGame(endReason2, !DataManager.Player.Ads.HasPurchasedAdRemoval);
        }
        else
        {
            __instance.Manager.CheckEndGameViaTasks();
        }

        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.IsGameOverDueToDeath))]
    public static void IsGameOverDueToDeathPatch(LogicGameFlowNormal __instance, ref bool __result)
    {
        if (CustomGameModeManager.IsClassic())
        {
            __result = false;
        }
    }

    public static ValueTuple<int, int> GetPlayerCounts() => GetPlayerCounts(out _);

    private static (int Opponents, int Impostors) GetPlayerCounts(out PlayerControl? solo)
    {
        var players = MiscUtils.GetImpactfulLivingPlayers();
        solo = players.FirstOrDefault(x => x.Data.Role is SoloImpostorRole);
        var impostors = players.Count(x => x.Data.Role is not SoloImpostorRole && x.IsImpostorAligned());
        var opponents = players.Count - impostors;
        // The solo finale requires at most two living players, even with benign neutrals.
        if (solo != null || (impostors > 0 && opponents > 0))
        {
            opponents = Helpers.GetAlivePlayers().Count - impostors;
        }

        return (opponents, impostors);
    }
}
