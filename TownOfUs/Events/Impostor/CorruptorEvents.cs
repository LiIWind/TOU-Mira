using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Events.Impostor;

public static class CorruptorEvents
{
    [RegisterEvent]
    public static void CompleteTaskEventHandler(CompleteTaskEvent @event)
    {
        var player = @event.Player;
        if (!player.AmOwner || !CorruptorRole.HasRealTasks(player))
        {
            return;
        }

        var corrupted = CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>()
            .SelectMany(x => x.CorruptedConsoles)
            .ToHashSet();
        if (corrupted.Count == 0)
        {
            return;
        }

        var consoleId = FindCorruptedConsole(player, @event.Task, corrupted);
        if (consoleId == null)
        {
            return;
        }

        CorruptorRole.RpcTriggerCorruption(player, consoleId.Value, @event.Task.Id);
    }

    private static int? FindCorruptedConsole(PlayerControl player, PlayerTask task, HashSet<int> corrupted)
    {
        // The task's own console(s). A completed multi-step task may no longer report any.
        try
        {
            foreach (var console in task.FindConsoles())
            {
                if (console != null && corrupted.Contains(console.ConsoleId))
                {
                    return console.ConsoleId;
                }
            }
        }
        catch
        {
            // Fall back to proximity below.
        }

        // Fallback: the player is standing at the console that matches the task type.
        if (!ShipStatus.Instance)
        {
            return null;
        }

        var position = player.GetTruePosition();
        return ShipStatus.Instance.AllConsoles
            .Where(x => x != null && corrupted.Contains(x.ConsoleId) && CorruptorRole.ConsoleServesTask(x, task.TaskType) &&
                        Vector2.Distance(position, x.transform.position) <= x.UsableDistance + 0.5f)
            .OrderBy(x => Vector2.Distance(position, x.transform.position))
            .Select(x => (int?)x.ConsoleId)
            .FirstOrDefault();
    }

    [RegisterEvent]
    public static void StartMeetingEventHandler(StartMeetingEvent _)
    {
        var options = OptionGroupSingleton<CorruptorOptions>.Instance;

        if (!options.CorruptionsPersistThroughMeetings)
        {
            CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>().Do(role => role.CorruptedConsoles.Clear());
        }

        // A duration of 0 means the mark lasts until the meeting.
        if (options.MarkDuration <= 0f)
        {
            ModifierUtils.GetActiveModifiers<CorruptedMarkModifier>().Do(mod => mod.RemoveSelf());
        }
    }
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class CorruptorHudPatch
{
    private static readonly int Outline = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor");

    private static readonly HashSet<int> OutlinedConsoles = [];

    [HarmonyPostfix]
    public static void Postfix()
    {
        var corrupted = new HashSet<int>();
        if (PlayerControl.LocalPlayer && ShipStatus.Instance && !MeetingHud.Instance &&
            PlayerControl.LocalPlayer.IsImpostorAligned())
        {
            foreach (var role in CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>())
            {
                corrupted.UnionWith(role.CorruptedConsoles);
            }
        }

        if (corrupted.Count == 0 && OutlinedConsoles.Count == 0)
        {
            return;
        }

        if (!ShipStatus.Instance)
        {
            OutlinedConsoles.Clear();
            return;
        }

        foreach (var console in ShipStatus.Instance.AllConsoles)
        {
            if (console == null || !console || !console.Image)
            {
                continue;
            }

            var id = console.ConsoleId;
            if (corrupted.Contains(id))
            {
                var material = console.Image.material;
                material.SetFloat(Outline, 1f);
                material.SetColor(OutlineColor, TownOfUsColors.Corruptor);
                OutlinedConsoles.Add(id);
            }
            else if (OutlinedConsoles.Remove(id))
            {
                console.Image.material.SetFloat(Outline, 0f);
            }
        }
    }
}
