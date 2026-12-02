using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using TownOfUs.Modifiers.Game;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class CorruptorRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    /// <summary>
    /// Consoles this Corruptor has corrupted, as indexes in <see cref="ShipStatus.AllConsoles"/> (the same on every client).
    /// A console's own id is not enough: it only tells apart consoles of the same task type.
    /// Kept identical on every client by the RPCs below.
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
        // Read the task objects, which every client creates for every player. TaskInfo.TypeId is not part of the synced
        // player data, so on clients other than the host it is 0 for everyone once that data has been received.
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || !HasRealTasks(player) || player.Data.Disconnected || player.myTasks == null)
            {
                continue;
            }

            foreach (var playerTask in player.myTasks)
            {
                if (playerTask != null && playerTask.TryCast<NormalPlayerTask>() != null &&
                    ConsoleServesTask(console, playerTask.TaskType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The console at the given index in <see cref="ShipStatus.AllConsoles"/>.
    /// </summary>
    public static Console? FindConsole(int consoleIndex)
    {
        if (!ShipStatus.Instance || consoleIndex < 0 || consoleIndex >= ShipStatus.Instance.AllConsoles.Length)
        {
            return null;
        }

        var console = ShipStatus.Instance.AllConsoles[consoleIndex];
        return console ? console : null;
    }

    [MethodRpc((uint)TownOfUsRpc.CorruptConsole)]
    public static void RpcCorruptConsole(PlayerControl corruptor, int consoleIndex)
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

        role.CorruptedConsoles.Add(consoleIndex);
    }

    [MethodRpc((uint)TownOfUsRpc.TriggerCorruption)]
    public static void RpcTriggerCorruption(PlayerControl victim, int consoleIndex, uint taskId)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(victim);
            return;
        }

        var corruptors = CustomRoleUtils.GetActiveRolesOfType<CorruptorRole>()
            .Where(x => x.CorruptedConsoles.Contains(consoleIndex))
            .ToList();

        if (corruptors.Count == 0 || !HasRealTasks(victim))
        {
            return;
        }

        // The corruption is consumed.
        corruptors.ForEach(x => x.CorruptedConsoles.Remove(consoleIndex));

        var options = OptionGroupSingleton<CorruptorOptions>.Instance;

        if (options.ResetTaskProgress)
        {
            CorruptorTaskReset.Begin(victim, consoleIndex, taskId);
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
}
