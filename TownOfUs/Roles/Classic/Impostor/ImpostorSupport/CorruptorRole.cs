using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using TownOfUs.Modifiers.Game;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class CorruptorRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    /// <summary>
    /// Console ids this Corruptor has corrupted. Kept identical on every client by the RPCs below.
    /// </summary>
    [HideFromIl2Cpp]
    public HashSet<int> CorruptedConsoles { get; } = [];

    public DoomableType DoomHintType => DoomableType.Fearmonger;
    public string IdPart => "Corruptor";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Corruptor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Blackmailer, "TouMira.Role.Impostor.Corruptor", 1.45f),
        UseVanillaKillButton = true,
        Icon = TouRoleIcons.Blackmailer,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
        IntroSound = TouAudio.ImpostorIntroSound
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.CorruptorCorrupt", "Corrupt"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.CorruptorCorrupt.WikiDescription"),
            TouImpAssets.PoisonSprite)
    ];

    public void LobbyStart()
    {
        CorruptedConsoles.Clear();
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        CorruptedConsoles.Clear();
    }

    /// <summary>
    /// A player has "real" tasks when they are not impostor-aligned and their role's tasks count toward the task bar.
    /// </summary>
    public static bool HasRealTasks(PlayerControl? player)
    {
        if (player == null || !player || player.Data == null || player.Data.Role == null)
        {
            return false;
        }

        if (player.IsImpostorAligned() || !player.Data.Role.TasksCountTowardProgress)
        {
            return false;
        }

        return !player.HasModifier<AllianceGameModifier>(x => !x.DoesTasks);
    }

    /// <summary>
    /// Whether a console serves the given task type (single-step or multi-step consoles).
    /// </summary>
    public static bool ConsoleServesTask(Console console, TaskTypes taskType)
    {
        if (console.TaskTypes != null && console.TaskTypes.Contains(taskType))
        {
            return true;
        }

        return console.ValidTasks != null && console.ValidTasks.Any(set => set.taskType == taskType);
    }

    /// <summary>
    /// Whether any player with real tasks has a task that can be done at this console.
    /// </summary>
    public static bool ConsoleHasAttachedTask(Console console)
    {
        if (!ShipStatus.Instance || !GameData.Instance)
        {
            return false;
        }

        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null || info.Disconnected || info.Tasks == null || !HasRealTasks(info.Object))
            {
                continue;
            }

            foreach (var taskInfo in info.Tasks)
            {
                var task = ShipStatus.Instance.GetTaskById(taskInfo.TypeId);
                if (task != null && ConsoleServesTask(console, task.TaskType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static Console? FindConsole(int consoleId)
    {
        if (!ShipStatus.Instance)
        {
            return null;
        }

        return ShipStatus.Instance.AllConsoles.FirstOrDefault(x => x != null && x.ConsoleId == consoleId);
    }

    [MethodRpc((uint)TownOfUsRpc.CorruptConsole)]
    public static void RpcCorruptConsole(PlayerControl corruptor, int consoleId)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(corruptor);
            return;
        }

        if (corruptor.Data.Role is not CorruptorRole role)
        {
            Error("RpcCorruptConsole - Invalid Corruptor");
            return;
        }

        role.CorruptedConsoles.Add(consoleId);
    }

    [MethodRpc((uint)TownOfUsRpc.TriggerCorruption)]
    public static void RpcTriggerCorruption(PlayerControl victim, int consoleId, uint taskId)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(victim);
            return;
        }

        var corruptors = CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>()
            .Where(x => x.CorruptedConsoles.Contains(consoleId))
            .ToList();

        if (corruptors.Count == 0 || !HasRealTasks(victim))
        {
            return;
        }

        // The corruption is consumed.
        corruptors.ForEach(x => x.CorruptedConsoles.Remove(consoleId));

        var options = OptionGroupSingleton<CorruptorOptions>.Instance;

        if (options.ResetTaskProgress)
        {
            ResetTask(victim, consoleId, taskId);
        }

        victim.AddModifier<CorruptedMarkModifier>();

        if (victim.AmOwner && options.VictimIsNotified)
        {
            var notif = Helpers.CreateAndShowNotification(
                $"<b>{TownOfUsColors.ImpSoft.ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.CorruptorVictimNotification")}</color></b>",
                Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Blackmailer);
            notif.Text.SetOutlineThickness(0.35f);
        }
    }

    private static IEnumerator CoClearTaskInfo(byte playerId, uint taskId)
    {
        var elapsed = 0f;
        while (elapsed < 5f)
        {
            var data = GameData.Instance ? GameData.Instance.GetPlayerById(playerId) : null;
            var info = data?.Tasks?.ToArray().FirstOrDefault(x => x.Id == taskId);
            if (info == null)
            {
                yield break;
            }

            if (info.Complete)
            {
                info.Complete = false;
                GameData.Instance.RecomputeTaskCounts();
                if (AmongUsClient.Instance.AmHost)
                {
                    data!.MarkDirty();
                }

                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private static void ResetTask(PlayerControl victim, int consoleId, uint taskId)
    {
        // Global task bar. The vanilla completion RPC may arrive after this one, so wait (bounded) until
        // the task is flagged complete on this client, then clear it and recount.
        Coroutines.Start(CoClearTaskInfo(victim.PlayerId, taskId));

        if (!victim.AmOwner)
        {
            return;
        }

        // Local task state: only the owner has the PlayerTask objects.
        var task = victim.myTasks.ToArray().FirstOrDefault(x => x.Id == taskId);
        if (task == null)
        {
            return;
        }

        if (task.TryCast<NormalPlayerTask>() is { } normalTask)
        {
            // Multi-step tasks go back to the first step handled by the corrupted console.
            var step = 0;
            var console = FindConsole(consoleId);
            var set = console?.ValidTasks?.FirstOrDefault(x => x.taskType == normalTask.TaskType);
            if (set != null && set.taskStep != null)
            {
                step = set.taskStep.min;
            }

            normalTask.taskStep = step;
            normalTask.UpdateArrowAndLocation();
        }
    }
}
