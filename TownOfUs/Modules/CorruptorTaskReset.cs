using System.Collections;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using Reactor.Utilities;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Modules;

/// <summary>
/// Takes a corrupted task away from its owner again, on every client, and keeps the host from ending the game over a
/// task that is about to be taken away.
/// </summary>
public static class CorruptorTaskReset
{
    private const float CompletionTimeout = 5f;
    private const float MinigameTimeout = 2f;
    private const float TaskWinHoldSeconds = 1f;

    private static readonly HashSet<(byte PlayerId, uint TaskId)> PendingResets = [];
    private static float? _tasksCompleteSince;

    /// <summary>
    /// Gets a value indicating whether all tasks are complete, but the game must not end because of it yet.
    /// </summary>
    public static bool IsTaskWinHeld { get; private set; }

    public static void Clear()
    {
        PendingResets.Clear();
        ReleaseTaskWin();
    }

    /// <summary>
    /// Called on every client once a corruption was triggered. Does nothing for tasks that cannot be done twice.
    /// </summary>
    public static void Begin(PlayerControl victim, int consoleIndex, uint taskId)
    {
        var task = FindTask(victim, taskId);
        if (task == null || TimeLordRewindSystem.ConsumesObjects(task.TaskType) ||
            !PendingResets.Add((victim.PlayerId, taskId)))
        {
            return;
        }

        Coroutines.Start(CoReset(victim.PlayerId, consoleIndex, taskId, victim.AmOwner ? Minigame.Instance : null));
    }

    /// <summary>
    /// Whether the host has to wait before ending the game, given that all tasks are complete. The completion of a
    /// corrupted task can arrive before the RPC that triggers the corruption, so while one is possible "all tasks
    /// complete" has to last for a moment. Never holds for longer than that.
    /// </summary>
    public static bool HoldTaskWin()
    {
        if (!OptionGroupSingleton<CorruptorOptions>.Instance.ResetTaskProgress ||
            (PendingResets.Count == 0 &&
             !CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>().Any(x => x.CorruptedConsoles.Count > 0)))
        {
            ReleaseTaskWin();
            return false;
        }

        _tasksCompleteSince ??= Time.time;
        IsTaskWinHeld = Time.time - _tasksCompleteSince.Value < TaskWinHoldSeconds;
        return IsTaskWinHeld;
    }

    /// <summary>
    /// Called when the tasks are not (or no longer) all complete.
    /// </summary>
    public static void ReleaseTaskWin()
    {
        _tasksCompleteSince = null;
        IsTaskWinHeld = false;
    }

    private static NormalPlayerTask? FindTask(PlayerControl player, uint taskId)
    {
        var task = player.myTasks.ToArray().FirstOrDefault(x => x != null && x.Id == taskId);
        return task == null ? null : task.TryCast<NormalPlayerTask>();
    }

    private static IEnumerator CoReset(byte playerId, int consoleIndex, uint taskId, Minigame? minigame)
    {
        var cleared = false;
        var elapsed = 0f;

        // The completion may arrive after the RPC that triggered the corruption, so wait (bounded) until it is known here.
        while (!cleared && elapsed < CompletionTimeout)
        {
            yield return null;
            elapsed += Time.deltaTime;

            var player = MiscUtils.PlayerById(playerId);
            if (!ShipStatus.Instance || player == null || !player || player.Data == null)
            {
                break;
            }

            var info = player.Data.FindTaskById(taskId);
            var task = FindTask(player, taskId);
            if (info == null || task == null)
            {
                break;
            }

            // The host's own reset may already have been synced, so the task object counts as well.
            if (!info.Complete && !task.IsComplete)
            {
                continue;
            }

            info.Complete = false;
            GameData.Instance.RecomputeTaskCounts();
            if (AmongUsClient.Instance.AmHost)
            {
                player.Data.MarkDirty();
            }

            // Only the victim's own task count has changed.
            if (player.Data.Role is SnitchRole snitch)
            {
                snitch.RecalculateTaskStage(true);
            }

            cleared = true;
        }

        PendingResets.Remove((playerId, taskId));
        if (!cleared)
        {
            yield break;
        }

        // The owner's minigame still uses the task while it closes.
        elapsed = 0f;
        while (minigame != null && minigame && elapsed < MinigameTimeout)
        {
            yield return null;
            elapsed += Time.deltaTime;
        }

        if (minigame != null && minigame)
        {
            minigame.Close();
        }

        var victim = MiscUtils.PlayerById(playerId);
        if (!ShipStatus.Instance || victim == null || !victim)
        {
            yield break;
        }

        var normalTask = FindTask(victim, taskId);
        if (normalTask != null)
        {
            ResetTaskObject(normalTask, CorruptorRole.FindConsole(consoleIndex), victim.AmOwner);
        }
    }

    private static void ResetTaskObject(NormalPlayerTask task, Console? console, bool isOwner)
    {
        // Back to the first step handled by the corrupted console. The fuel tasks number their console steps differently
        // (by the stage stored in Data), so they start over.
        var step = 0;
        if (task.TaskType is not (TaskTypes.FuelEngines or TaskTypes.ExtractFuel))
        {
            var set = console?.ValidTasks?.FirstOrDefault(x => x.taskType == task.TaskType);
            if (set != null && set.taskStep != null)
            {
                step = set.taskStep.min;
            }
        }

        // Same as Time Lord's undo: Initialize gives the task fresh Data. A finished timer (e.g. Inspect Sample) is not
        // part of it, and would let the task be finished right away.
        task.taskStep = Math.Clamp(step, 0, Math.Max(0, task.MaxStep - 1));
        task.TimerStarted = NormalPlayerTask.TimerState.NotStarted;
        task.Initialize();

        if (isOwner)
        {
            task.UpdateArrowAndLocation();
        }
    }
}
