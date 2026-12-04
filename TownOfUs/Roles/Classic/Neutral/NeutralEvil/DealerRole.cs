using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.GameOver;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class DealerRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, IProgressTally
{
    private MeetingMenu meetingMenu;

    // Kept on every client, so that any host can enforce the limits.
    public int BetsThisMeeting { get; set; }
    public int TotalBets { get; set; }
    public byte LastTargetId { get; set; } = byte.MaxValue;

    /// <summary>
    /// Gets or sets the number of players who lost their life to this Dealer's wheel.
    /// </summary>
    public int Victims { get; set; }

    public bool MetWinCon => Victims >= VictimsRequired;

    private static int VictimsRequired => (int)OptionGroupSingleton<DealerOptions>.Instance.VictimsToWin;

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Dealer";
    public Color RoleColor => TownOfUsColors.Dealer;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralEvil;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.DealerIcon, "TouMira.Role.Neutral.Dealer", 1.45f),
        IntroSound = LilWindAssets.DealerIntroSound,
        Icon = LilWindAssets.DealerIcon,
        OptionsScreenshot = TouBanners.NeutralRoleBanner,
        GhostRole = (RoleTypes)RoleId.Get<NeutralGhostRole>()
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Bet", "Bet"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.SelectiveMeeting"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Bet.WikiDescription"),
                    LilWindAssets.DealerIcon)
            ];
        }
    }

    private bool HasBetsLeft
    {
        get
        {
            var options = OptionGroupSingleton<DealerOptions>.Instance;
            return BetsThisMeeting < (int)options.BetsPerMeeting &&
                   ((int)options.TotalBetsPerGame == 0 || TotalBets < (int)options.TotalBetsPerGame);
        }
    }

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    public override void SpawnTaskHeader(PlayerControl playerControl)
    {
        if (!playerControl.AmOwner)
        {
            return;
        }

        ImportantTextTask orCreateTask = PlayerTask.GetOrCreateTask<ImportantTextTask>(playerControl, 0);
        orCreateTask.Text =
            $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralEvilTaskHeader")}</color>";
        orCreateTask.name = "NeutralRoleText";
    }

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        ResetState();

        if (Player.AmOwner)
        {
            meetingMenu = new MeetingMenu(
                this,
                ClickOffer,
                MiraLocaleManager.Get("TownOfUsMira.Role.DealerBet", "Bet"),
                MeetingAbilityType.Click,
                TouAssets.Guess,
                null!,
                IsExempt);
        }
    }

    public override void OnMeetingStart()
    {
        RoleBehaviourStubs.OnMeetingStart(this);

        if (Player.AmOwner)
        {
            meetingMenu.GenButtons(MeetingHud.Instance, !Player.HasDied() && !Player.HasModifier<JailedModifier>());
        }
    }

    public override void OnVotingComplete()
    {
        RoleBehaviourStubs.OnVotingComplete(this);

        if (Player.AmOwner)
        {
            meetingMenu.HideButtons();
        }
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);

        if (Player.AmOwner)
        {
            meetingMenu?.Dispose();
            meetingMenu = null!;
        }
    }

    public void LobbyStart()
    {
        ResetState();
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        if (Player.HasDied())
        {
            return false;
        }

        if (MetWinCon)
        {
            return true;
        }

        // A living Dealer with a victim shares the win of others. There is none to share in a draw or an aborted game,
        // and a green win belongs to that player alone.
        return Victims > 0 && OptionGroupSingleton<DealerOptions>.Instance.SharesWinAfterVictim &&
               gameOverReason != CustomGameOver.GameOverReason<DealerJackpotGameOver>() &&
               gameOverReason != CustomGameOver.GameOverReason<DrawGameOver>() &&
               gameOverReason != CustomGameOver.GameOverReason<HostGameOver>();
    }

    // Only enough victims end the game.
    public bool WinConditionMet()
    {
        return MetWinCon && !Player.HasDied();
    }

    public bool ProgressOnName(bool localDead, bool inMeeting, bool amOwner, out string progress)
    {
        if (amOwner || localDead)
        {
            progress = $"{TownOfUsColors.Dealer.ToTextColor()}({Victims}/{VictimsRequired})</color>";
            return true;
        }

        progress = string.Empty;
        return false;
    }

    public string ProgressOnSummaryNormal => string.Empty;
    public string ProgressOnSummaryDetailed => $"({Victims}/{VictimsRequired})";

    [HideFromIl2Cpp]
    public void HideBetButton(byte targetId)
    {
        meetingMenu?.HideSingle(targetId);
    }

    private void ResetState()
    {
        BetsThisMeeting = 0;
        TotalBets = 0;
        Victims = 0;
        LastTargetId = byte.MaxValue;
    }

    [HideFromIl2Cpp]
    private void ClickOffer(PlayerVoteArea voteArea, MeetingHud meetingHud)
    {
        if (!DealerBets.IsVotingPhase)
        {
            return;
        }

        var target = voteArea.GetPlayer();
        if (target == null || IsExempt(voteArea))
        {
            HideBetButton(voteArea.PlayerId);
            return;
        }

        // Only one wheel at a time. The button stays for later.
        if (!DealerBets.CanStartBet())
        {
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.DealerCannotBetNow"));
            return;
        }

        RpcOfferBet(Player, target);
    }

    [HideFromIl2Cpp]
    private bool IsExempt(PlayerVoteArea voteArea)
    {
        var target = voteArea.GetPlayer();
        return voteArea.PlayerId == Player.PlayerId || Player.HasDied() || Player.HasModifier<JailedModifier>() ||
               voteArea.AmDead ||
               target == null || target.HasDied() || target.HasModifier<JailedModifier>() ||
               DealerBets.ByTarget.ContainsKey(voteArea.PlayerId) ||
               !HasBetsLeft ||
               (LastTargetId == voteArea.PlayerId &&
                !OptionGroupSingleton<DealerOptions>.Instance.CanBetOnSamePlayerTwiceInARow);
    }

    /// <summary>
    /// Undoes a prosecution made by a player whose vote does not count.
    /// </summary>
    [HideFromIl2Cpp]
    public static void RevokeProsecution(PlayerControl player)
    {
        if (player.Data.Role is ProsecutorRole prosecutor)
        {
            prosecutor.HasProsecuted = false;
            prosecutor.ProsecuteVictim = byte.MaxValue;
        }
    }

    /// <summary>
    /// The Dealer asks for a bet. Only the host decides if it is valid (the target may be voting at the same time).
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerOfferBet)]
    public static void RpcOfferBet(PlayerControl dealer, PlayerControl target)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(dealer);
            return;
        }

        if (dealer.Data.Role is not DealerRole role)
        {
            Error("RpcOfferBet - Invalid Dealer");
            return;
        }

        if (!PlayerControl.LocalPlayer.IsHost() || !DealerBets.CanStartBet() || !target)
        {
            return;
        }

        var voteArea = MeetingHud.Instance.playerStates.FirstOrDefault(x => x.PlayerId == target.PlayerId);
        if (voteArea == null || role.IsExempt(voteArea))
        {
            return;
        }

        var hadVoted = target.GetVoteData().Votes.Count > 0 || voteArea.DidVote;
        RpcConfirmBet(PlayerControl.LocalPlayer, dealer.PlayerId, target.PlayerId, hadVoted);
    }

    /// <summary>
    /// The host accepted the bet: every client opens it.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerConfirmBet)]
    public static void RpcConfirmBet(PlayerControl host, byte dealerId, byte targetId, bool hadVoted)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(host);
            return;
        }

        var target = MiscUtils.PlayerById(targetId);
        if (!host.IsHost() || !MeetingHud.Instance || !target)
        {
            return;
        }

        DealerBets.Begin(dealerId, targetId);
        if (!hadVoted)
        {
            RevokeVote(target);
        }

        var dealer = MiscUtils.PlayerById(dealerId);
        if (dealer && dealer.Data.Role is DealerRole role)
        {
            role.BetsThisMeeting++;
            role.TotalBets++;
            role.LastTargetId = targetId;

            if (dealer.AmOwner)
            {
                if (role.HasBetsLeft)
                {
                    role.HideBetButton(targetId);
                }
                else
                {
                    role.meetingMenu?.HideButtons();
                }

                ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.DealerOfferSent")
                    .Replace("<player>", target.Data.PlayerName));
            }
        }

        if (target.AmOwner)
        {
            foreach (var voteArea in MeetingHud.Instance.playerStates)
            {
                voteArea.ClearButtons();
            }

            MeetingHud.Instance.SkipVoteButton.ClearButtons();
            Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.Dealer));
            DealerBetPrompt.Open(MeetingHud.Instance);
        }
    }

    /// <summary>
    /// The target chose a colour. Only the host reacts, by spinning the wheel.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerChooseBet)]
    public static void RpcChooseBet(PlayerControl target, byte color)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(target);
            return;
        }

        if (PlayerControl.LocalPlayer.IsHost())
        {
            DealerBets.HostSpin(target, (DealerColor)color);
        }
    }

    /// <summary>
    /// The host has spun the wheel: everyone watches it. Nothing happens until it stops.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerSpinWheel)]
    public static void RpcSpinWheel(PlayerControl host, byte dealerId, byte targetId, byte color, byte pocket)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(host);
            return;
        }

        var target = MiscUtils.PlayerById(targetId);
        if (!host.IsHost() || !MeetingHud.Instance || !target || pocket >= DealerWheel.PocketCount)
        {
            return;
        }

        // This client may have dropped the bet already, if it saw the Dealer leave or die before the host did.
        if (!DealerBets.ByTarget.ContainsKey(targetId))
        {
            DealerBets.Begin(dealerId, targetId);
        }

        var bet = DealerBets.ByTarget[targetId];
        if (bet.State is not DealerBetState.Pending)
        {
            return;
        }

        bet.Choice = (DealerColor)color;
        bet.Pocket = pocket;
        bet.Elapsed = 0f;
        bet.State = DealerBetState.Spinning;

        if (target.AmOwner)
        {
            DealerBetPrompt.CloseActive();
        }

        // Nobody votes while the wheel spins. The overlay takes all clicks.
        foreach (var voteArea in MeetingHud.Instance.playerStates)
        {
            voteArea.ClearButtons();
        }

        MeetingHud.Instance.SkipVoteButton.ClearButtons();
        DealerWheelOverlay.Open(MeetingHud.Instance, target.Data.PlayerName, bet);
    }

    /// <summary>
    /// The wheel has stopped. Every client works out the same outcome; the host carries out the death.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerFinishBet)]
    public static void RpcFinishBet(PlayerControl host, byte targetId)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(host);
            return;
        }

        var target = MiscUtils.PlayerById(targetId);
        if (!host.IsHost() || !target || !DealerBets.ByTarget.TryGetValue(targetId, out var bet) ||
            bet.State is not DealerBetState.Spinning)
        {
            return;
        }

        bet.State = DealerBetState.Finished;
        DealerWheelOverlay.CloseActive();

        var dealer = MiscUtils.PlayerById(bet.DealerId);
        if (bet.Outcome is DealerBetOutcome.TargetDies && dealer && dealer.Data.Role is DealerRole role)
        {
            role.Victims++;
        }
        else if (bet.Outcome is DealerBetOutcome.Jackpot)
        {
            DealerBets.JackpotWinnerId = targetId;
        }

        ShowResult(target, bet);
    }

    // The host had no vote from the target when it accepted the bet, so one that was cast in the meantime does not count.
    // Votes the host already had are kept.
    [HideFromIl2Cpp]
    private static void RevokeVote(PlayerControl target)
    {
        var voteData = target.GetVoteData();
        var voteArea = MeetingHud.Instance.playerStates.FirstOrDefault(x => x.PlayerId == target.PlayerId);
        if (voteArea == null || (voteData.Votes.Count == 0 && !voteArea.DidVote))
        {
            return;
        }

        voteData.Votes.Clear();
        voteData.SetRemainingVotes(Math.Max(1, voteData.VotesRemaining));
        RevokeProsecution(target);
        voteArea.UnsetVote();
        MeetingHud.Instance.ClearVote(voteArea.PlayerId, target.AmOwner);

        if (!target.AmOwner)
        {
            return;
        }

        foreach (var area in MeetingHud.Instance.playerStates)
        {
            area.ThumbsDown.enabled = false;
            area.VoteComplete = false;
        }

        MeetingHud.Instance.SkipVoteButton.VoteComplete = false;
        MeetingHud.Instance.SkipVoteButton.gameObject.SetActive(true);
    }

    [HideFromIl2Cpp]
    private static void ShowResult(PlayerControl target, DealerBet bet)
    {
        var message = MiraLocaleManager.Get($"TownOfUsMira.Role.DealerResult{bet.Outcome}")
            .Replace("<player>", target.Data.PlayerName)
            .Replace("<choice>", MiraLocaleManager.Get($"TownOfUsMira.Role.DealerColor{bet.Choice}"))
            .Replace("<number>", DealerWheel.GetNumber(bet.Pocket).ToString(TownOfUsPlugin.Culture))
            .Replace("<pocket>", MiraLocaleManager.Get($"TownOfUsMira.Role.DealerColor{DealerWheel.GetColor(bet.Pocket)}"));
        var title =
            $"<color=#{TownOfUsColors.Dealer.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.DealerMessageTitle")}</color>";
        MiscUtils.AddFakeChat(PlayerControl.LocalPlayer.Data, title, message, false, true);
    }

    [HideFromIl2Cpp]
    private static void ShowNotification(string message)
    {
        var notif = Helpers.CreateAndShowNotification(
            $"<b>{message}</b>", Color.white, new Vector3(0f, 1f, -20f), spr: LilWindAssets.DealerIcon);
        notif.AdjustNotification();
    }
}
