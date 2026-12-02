using AmongUs.GameOptions;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Neutral;

public sealed class DealerRole(IntPtr cppPtr)
    : NeutralRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    private MeetingMenu meetingMenu;

    // Kept on every client, so that any host can enforce the limits.
    public int BetsThisMeeting { get; set; }
    public int TotalBets { get; set; }
    public byte LastTargetId { get; set; } = byte.MaxValue;

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Dealer";
    public Color RoleColor => TownOfUsColors.Dealer;
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;
    public RoleAlignment RoleAlignment => RoleAlignment.NeutralBenign;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Mercenary, "TouMira.Role.Neutral.Dealer", 1.45f),
        IntroSound = TouAudio.ToppatIntroSound,
        Icon = TouRoleIcons.Mercenary,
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
                    TouNeutAssets.BribeSprite)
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
            $"{TownOfUsColors.Neutral.ToTextColor()}{MiraLocaleManager.Get("NeutralBenignTaskHeader")}</color>";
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
        ResetState();

        if (Player.AmOwner)
        {
            meetingMenu?.Dispose();
            meetingMenu = null!;
        }
    }

    public void LobbyStart()
    {
        ResetState();
        DealerBets.Clear();
    }

    public override bool DidWin(GameOverReason gameOverReason)
    {
        return !Player.HasDied();
    }

    public bool WinConditionMet()
    {
        var hasLivingHalters = MiscUtils.NKillersAliveCount > 0 ||
                               MiscUtils.ImpAliveCount > 0 || MiscUtils.CrewKillersAliveCount > 0 ||
                               (MiscUtils.GameHaltersAliveCount > 0 && Helpers.GetAlivePlayers().Count > 1)
                               || Helpers.GetAlivePlayers().All(x =>
                                   (x.IsCrewmate() || x.Is(RoleAlignment.NeutralBenign)) && !x.IsImpostorAligned());
        var dealerCount = CustomRoleUtils.GetActiveRolesOfType<DealerRole>().Count(x => !x.Player.HasDied());

        return dealerCount != 0 && MiscUtils.NonGameEndingNeutralCount != 0 &&
               Helpers.GetAlivePlayers().Count <= 3 && !hasLivingHalters;
    }

    [HideFromIl2Cpp]
    public void HideBetButton(byte targetId)
    {
        meetingMenu?.HideSingle(targetId);
    }

    private void ResetState()
    {
        BetsThisMeeting = 0;
        TotalBets = 0;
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
        if (target == null || IsExempt(voteArea) || !CanVoteNow(target))
        {
            HideBetButton(voteArea.PlayerId);
            return;
        }

        RpcOfferBet(Player, target);
    }

    [HideFromIl2Cpp]
    private bool IsExempt(PlayerVoteArea voteArea)
    {
        var target = voteArea.GetPlayer();
        return voteArea.PlayerId == Player.PlayerId || Player.HasDied() || Player.HasModifier<JailedModifier>() ||
               voteArea.AmDead || voteArea.DidVote ||
               target == null || target.HasDied() || target.HasModifier<JailedModifier>() ||
               DealerBets.ByTarget.ContainsKey(voteArea.PlayerId) ||
               !HasBetsLeft ||
               (LastTargetId == voteArea.PlayerId &&
                !OptionGroupSingleton<DealerOptions>.Instance.CanBetOnSamePlayerTwiceInARow);
    }

    // Not part of IsExempt: vote data can still be from the previous meeting when the buttons are created.
    [HideFromIl2Cpp]
    private static bool CanVoteNow(PlayerControl target)
    {
        var voteData = target.GetVoteData();
        return voteData.Votes.Count == 0 && voteData.VotesRemaining > 0;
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

        if (!PlayerControl.LocalPlayer.IsHost() || !DealerBets.IsVotingPhase || !target)
        {
            return;
        }

        var voteArea = MeetingHud.Instance.playerStates.FirstOrDefault(x => x.PlayerId == target.PlayerId);
        if (voteArea == null || role.IsExempt(voteArea) || !CanVoteNow(target))
        {
            return;
        }

        RpcConfirmBet(PlayerControl.LocalPlayer, dealer.PlayerId, target.PlayerId);
    }

    /// <summary>
    /// The host accepted the bet: every client marks it as pending.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerConfirmBet)]
    public static void RpcConfirmBet(PlayerControl host, byte dealerId, byte targetId)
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
        RevokeVote(target);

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
    /// The target chose a bet. Only the host reacts, by flipping the coin.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerChooseBet)]
    public static void RpcChooseBet(PlayerControl target, byte kind)
    {
        if (LobbyBehaviour.Instance)
        {
            MiscUtils.RunAnticheatWarning(target);
            return;
        }

        if (PlayerControl.LocalPlayer.IsHost())
        {
            DealerBets.HostResolve(target, (DealerBetKind)kind);
        }
    }

    /// <summary>
    /// The host shares the outcome of the coin flip.
    /// </summary>
    [MethodRpc((uint)TownOfUsRpc.DealerResolveBet)]
    public static void RpcResolveBet(PlayerControl host, byte targetId, byte state)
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

        var betState = (DealerBetState)state;
        DealerBets.ByTarget[targetId] = betState;

        if (target.AmOwner)
        {
            DealerBetPrompt.CloseActive();
        }

        if (betState is DealerBetState.LostVote)
        {
            target.GetVoteData().VotesRemaining = 0;
            if (target.AmOwner)
            {
                MeetingHud.Instance.SkipVoteButton.VoteComplete = true;
                MeetingHud.Instance.SkipVoteButton.gameObject.SetActive(false);
            }
        }

        ShowResult(target, betState);
    }

    // The host accepted the bet, so it had not received a vote: one that was cast in the meantime does not count.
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
    private static void ShowResult(PlayerControl target, DealerBetState state)
    {
        var isDealer = DealerBets.DealerByTarget.TryGetValue(target.PlayerId, out var dealerId) &&
                       PlayerControl.LocalPlayer.PlayerId == dealerId;
        if (!target.AmOwner && !isDealer && !OptionGroupSingleton<DealerOptions>.Instance.AnnounceBetResults)
        {
            return;
        }

        var key = target.AmOwner ? "DealerResultSelf" : "DealerResult";
        var message = MiraLocaleManager.Get($"TownOfUsMira.Role.{key}{state}")
            .Replace("<player>", target.Data.PlayerName);
        var title =
            $"<color=#{TownOfUsColors.Dealer.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.DealerMessageTitle")}</color>";
        MiscUtils.AddFakeChat(PlayerControl.LocalPlayer.Data, title, message, false, true);

        if (target.AmOwner || isDealer)
        {
            ShowNotification(message);
        }
    }

    [HideFromIl2Cpp]
    private static void ShowNotification(string message)
    {
        var notif = Helpers.CreateAndShowNotification(
            $"<b>{message}</b>", Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Mercenary);
        notif.AdjustNotification();
    }
}
