using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using TownOfUs.Interfaces;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;
using AmongUs.GameOptions;

namespace TownOfUs.Roles.Neutral;

public sealed class AnarchistRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, IProgressTally
{
    /// <summary>
    /// Total seconds the ship has spent in sabotage while this Anarchist was alive.
    /// Counted by the host and synced to everyone with <see cref="RpcSyncProgress"/>.
    /// </summary>
    public float SabotageSeconds { get; set; }

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Anarchist";

    public Color RoleColor => TownOfUsColors.Anarchist;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralEvil;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Jester, "TouMira.Role.Neutral.Anarchist", 1.45f),
        Icon = TouRoleIcons.Jester,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        IntroSound = TouAudio.QuestionSound,
        CanUseVent = OptionGroupSingleton<AnarchistOptions>.Instance.CanVent,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    public string RoleLongDescription =>
        MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.TabDescription").Replace("<seconds>",
            $"{(int)OptionGroupSingleton<AnarchistOptions>.Instance.SabotageSecondsToWin}");

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription").Replace("<seconds>",
                   $"{(int)OptionGroupSingleton<AnarchistOptions>.Instance.SabotageSecondsToWin}") +
               MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.AnarchistDisrupt", "Disrupt"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.AnarchistDisrupt.WikiDescription"),
            TouNeutAssets.JesterPokeSprite)
    ];

    public bool MetWinCon => WinConditionMet();

    public bool WinConditionMet()
    {
        return !Player.HasDied() &&
               SabotageSeconds >= OptionGroupSingleton<AnarchistOptions>.Instance.SabotageSecondsToWin;
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        return WinConditionMet();
    }

    public bool ProgressOnName(bool localDead, bool inMeeting, bool amOwner, out string progress)
    {
        var opts = OptionGroupSingleton<AnarchistOptions>.Instance;
        if (amOwner || localDead && opts.ProgressVisibleToDead)
        {
            progress = $"{RoleColor.ToTextColor()}({(int)SabotageSeconds}/{(int)opts.SabotageSecondsToWin}s)</color>";
            return true;
        }

        progress = string.Empty;
        return false;
    }

    public string ProgressOnSummaryNormal => string.Empty;
    public string ProgressOnSummaryDetailed => string.Empty;

    public override void SpawnTaskHeader(PlayerControl playerControl)
    {
        if (!playerControl.AmOwner)
        {
            return;
        }

        var task = PlayerTask.GetOrCreateTask<ImportantTextTask>(playerControl, 0);
        task.Text = $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralEvilTaskHeader")}</color>";
        task.name = "NeutralRoleText";
    }

    public void LobbyStart()
    {
        SabotageSeconds = 0f;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
        SabotageSeconds = 0f;
    }

    public override bool CanUse(IUsable usable)
    {
        if (!GameManager.Instance.LogicUsables.CanUse(usable, Player))
        {
            return false;
        }

        var console = usable.TryCast<Console>()!;
        return console == null || console.AllowImpostor;
    }

    [MethodRpc((uint)TownOfUsRpc.AnarchistSyncProgress)]
    public static void RpcSyncProgress(PlayerControl anarchist, float seconds)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(anarchist);
            return;
        }

        if (anarchist.Data.Role is not AnarchistRole role)
        {
            Error("RpcSyncProgress - Invalid Anarchist");
            return;
        }

        role.SabotageSeconds = seconds;
    }
}
