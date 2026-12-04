using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class RussianRouletteRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, IProgressTally
{
    /// <summary>
    /// Number of pulls the Russian Roulette has survived. Kept identical on every client by <see cref="RpcRecordPull" />.
    /// </summary>
    public int PullsSurvived { get; set; }

    /// <summary>
    /// Set once <see cref="PullsSurvived" /> reaches the required number of pulls.
    /// </summary>
    public bool ReachedGoal { get; set; }

    public DoomableType DoomHintType => DoomableType.Death;
    public string IdPart => "RussianRoulette";

    public Color RoleColor => TownOfUsColors.RussianRoulette;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralEvil;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.RouletteIcon, "TouMira.Role.Neutral.RussianRoulette", 1.45f),
        CanUseVent = OptionGroupSingleton<RussianRouletteOptions>.Instance.CanVent,
        IntroSound = LilWindAssets.RouletteSpinSound,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        Icon = LilWindAssets.RouletteIcon,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    public bool MetWinCon => ReachedGoal;

    public static int PullsRequired => (int)OptionGroupSingleton<RussianRouletteOptions>.Instance.PullsToWin;

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.RussianRoulettePull", "Pull Trigger"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
            MiraLocaleManager.Get("TownOfUsMira.Role.RussianRoulettePull.WikiDescription"),
            LilWindAssets.RoulettePullButton)
    ];

    public bool ProgressOnName(bool localDead, bool inMeeting, bool amOwner, out string progress)
    {
        if (amOwner || localDead)
        {
            progress = $"{TownOfUsColors.RussianRoulette.ToTextColor()}({PullsSurvived}/{PullsRequired})</color>";
            return true;
        }

        progress = string.Empty;
        return false;
    }

    public string ProgressOnSummaryNormal => string.Empty;
    public string ProgressOnSummaryDetailed => $"({PullsSurvived}/{PullsRequired})";

    public override void SpawnTaskHeader(PlayerControl playerControl)
    {
        if (!playerControl.AmOwner)
        {
            return;
        }

        var orCreateTask = PlayerTask.GetOrCreateTask<ImportantTextTask>(playerControl, 0);
        orCreateTask.Text = $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralEvilTaskHeader")}</color>";
        orCreateTask.name = "NeutralRoleText";
    }

    public void LobbyStart()
    {
        PullsSurvived = 0;
        ReachedGoal = false;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);

        // The counters are deliberately kept here: a Roulette that reached the goal still wins with the winners
        // when "Win Ends Game" is off, even if they died afterwards (same as the Doomsayer).
        if (!Player.HasModifier<BasicGhostModifier>() && ReachedGoal)
        {
            Player.AddModifier<BasicGhostModifier>();
        }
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

    public bool WinConditionMet()
    {
        return OptionGroupSingleton<RussianRouletteOptions>.Instance.WinEndsGame && ReachedGoal && !Player.HasDied();
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        // With "Win Ends Game" the win is ending the game alive; a Russian Roulette that died first does not win later.
        return ReachedGoal && (!OptionGroupSingleton<RussianRouletteOptions>.Instance.WinEndsGame || !Player.HasDied());
    }

    /// <summary>
    /// Syncs a finished pull. Increments <see cref="PullsSurvived" /> on every client unless the pull was a suicide,
    /// and plays the optional gunshot for players close to the Russian Roulette.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.RouletteRecordPull)]
    public static void RpcRecordPull(PlayerControl roulette, byte outcome)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(roulette);
            return;
        }

        // The pull was made alive. A death confirmed before this arrives must not drop it on some clients only.
        var role = roulette.Data.Role as RussianRouletteRole ??
                   (roulette.HasDied() ? roulette.GetRoleWhenAlive() as RussianRouletteRole : null);
        if (role == null)
        {
            Error("RpcRecordPull - Invalid Russian Roulette");
            return;
        }

        var result = (RouletteOutcome)outcome;
        if (result is not RouletteOutcome.Suicide)
        {
            role.PullsSurvived++;
            if (role.PullsSurvived >= PullsRequired)
            {
                role.ReachedGoal = true;

                // Same as Deinitialize, for a goal that arrived after the death.
                if (roulette.HasDied() && !roulette.HasModifier<BasicGhostModifier>())
                {
                    roulette.AddModifier<BasicGhostModifier>();
                }
            }
        }

        if (result is not RouletteOutcome.Blank &&
            OptionGroupSingleton<RussianRouletteOptions>.Instance.GunshotAudibleNearby)
        {
            PlayGunshotIfNearby(roulette);
        }
    }

    /// <summary>
    /// Tells the target of a blank pull that the trigger was pulled on them.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.RouletteBlankNotify)]
    public static void RpcRouletteBlankNotify(PlayerControl roulette, PlayerControl target)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(roulette);
            return;
        }

        if (!target.AmOwner || roulette.Data.Role is not RussianRouletteRole)
        {
            return;
        }

        var notif = Helpers.CreateAndShowNotification(
            $"<b>{TownOfUsColors.RussianRoulette.ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.RussianRouletteTargetClick")}</color></b>",
            Color.white, new Vector3(0f, 1f, -20f), spr: LilWindAssets.RouletteIcon);
        notif.AdjustNotification();
    }

    private static void PlayGunshotIfNearby(PlayerControl roulette)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || !local || roulette == null || !roulette || !ShipStatus.Instance || local.Data == null)
        {
            return;
        }

        var radius = ShipStatus.Instance.CalculateLightRadius(local.Data);
        if (Vector2.Distance(local.transform.position, roulette.transform.position) <= radius)
        {
            TouAudio.PlaySound(TouAudio.LaserKillSound);
        }
    }
}
