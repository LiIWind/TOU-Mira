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
        if (!player.AmOwner || player.HasDied() || !CorruptorRole.HasRealTasks(player))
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

        var consoleIndex = FindCorruptedConsole(player, @event.Task, corrupted);
        if (consoleIndex == null)
        {
            return;
        }

        CorruptorRole.RpcTriggerCorruption(player, consoleIndex.Value, @event.Task.Id);
    }

    /// <summary>
    /// The corrupted console the player is standing at, if it serves the type of the completed task. Tasks completed from
    /// anywhere else (e.g. by the Taskmaster) trigger nothing.
    /// </summary>
    private static int? FindCorruptedConsole(PlayerControl player, PlayerTask task, HashSet<int> corrupted)
    {
        var position = player.GetTruePosition();
        int? nearest = null;
        var nearestDistance = float.MaxValue;

        foreach (var index in corrupted)
        {
            var console = CorruptorRole.FindConsole(index);
            if (console == null || !CorruptorRole.ConsoleServesTask(console, task.TaskType))
            {
                continue;
            }

            var distance = Vector2.Distance(position, console.transform.position);
            if (distance <= console.UsableDistance + 0.5f && distance < nearestDistance)
            {
                nearest = index;
                nearestDistance = distance;
            }
        }

        return nearest;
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

        var consoles = ShipStatus.Instance.AllConsoles;
        for (var i = 0; i < consoles.Length; i++)
        {
            var console = consoles[i];
            if (console == null || !console || !console.Image)
            {
                continue;
            }

            if (corrupted.Contains(i))
            {
                var material = console.Image.material;
                material.SetFloat(Outline, 1f);
                material.SetColor(OutlineColor, TownOfUsColors.Corruptor);
                OutlinedConsoles.Add(i);
            }
            else if (OutlinedConsoles.Remove(i))
            {
                console.Image.material.SetFloat(Outline, 0f);
            }
        }
    }
}
