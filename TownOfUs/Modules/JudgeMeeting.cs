using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.MeetingAbilities;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Voting;
using TownOfUs.MeetingAbilities.Classic.Crewmate.Power;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modules.Components;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Networking;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Neutral;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Modules;

internal static class JudgeMeeting
{
    private static MeetingHud? hud;
    private static int round;
    private static float pendingUntil;
    private static bool resultSent;
    private static bool prompted;
    private static readonly List<GameObject> markers = [];
    internal static readonly List<byte> Picks = [];
    internal static bool UsedThisGame;
    internal static JudgeRunoff? Runoff { get; private set; }
    internal static bool ControlsVoting => hud && hud == MeetingHud.Instance && Runoff != null;
    private static PlayerControl Local => PlayerControl.LocalPlayer;
    private static bool Host => AmongUsClient.Instance.AmHost;
    private static LogicOptionsNormal Options => GameManager.Instance.LogicOptions.TryCast<LogicOptionsNormal>()!;
    private static PlayerVoteArea? Area(byte id) => MeetingHud.Instance.playerStates.FirstOrDefault(x => x.PlayerId == id);
    private static bool SameMeeting(int token) => hud && hud == MeetingHud.Instance && !LobbyBehaviour.Instance &&
        round == token && token == HudManagerHelper.Instance.CurrentRound && !resultSent;

    internal static bool Current(int token) => SameMeeting(token) && DealerBets.IsVotingPhase;

    // The host can finish discussion before a slower client. Only a confirmed runoff
    // may advance the local HUD, never an incoming request or a stale meeting.
    internal static bool CanBegin(int token) => SameMeeting(token) &&
        (DealerBets.IsVotingPhase || hud!.state == MeetingHud.MeetingStates.Discussion);

    internal static void Start(MeetingHud meeting)
    {
        Clear();
        hud = meeting;
        round = HudManagerHelper.Instance.CurrentRound;
    }

    internal static void Clear()
    {
        HideMarkers();
        Picks.Clear();
        pendingUntil = 0;
        Runoff = null;
        resultSent = false;
        prompted = false;
        hud = null;
        round = 0;
    }

    private static bool Eligible(byte id)
    {
        var data = GameData.Instance.GetPlayerById(id);
        return data && data.Object && !data.Disconnected && !data.IsDead && data.Role is not SpectatorRole &&
               Area(id) is { AmDead: false };
    }

    internal static bool Candidate(byte id) => Eligible(id) &&
        !GameData.Instance.GetPlayerById(id).Object.HasModifier<JailedModifier>();

    internal static bool Available(PlayerControl judge) => Current(round) && !UsedThisGame && Runoff == null &&
        judge && judge.Data.Role is LilWindJudgeRole && Candidate(judge.PlayerId) &&
        Area(judge.PlayerId) is { DidVote: false } && judge.GetVoteData().Votes.Count == 0 &&
        !DealerBets.AnyOpen && !CustomRoleUtils.GetActiveRolesOfType<ProsecutorRole>().Any(p =>
            p.HasProsecuted && !p.Player.HasDied() && p.ProsecuteVictim != byte.MaxValue &&
            Eligible(p.ProsecuteVictim)) &&
        Options != null && (Options.GetVotingTime() <= 0 ||
            hud!.discussionTimer < Options.GetDiscussionTime() + Options.GetVotingTime());

    internal static bool CanPick => Time.unscaledTime >= pendingUntil && Available(Local) &&
        hud!.state == MeetingHud.MeetingStates.NotVoted;

    internal static void Request()
    {
        pendingUntil = Time.unscaledTime + 3;
        JudgeRpc.Request(Local, round, Picks[0], Picks[1]);
    }

    internal static void Reject()
    {
        pendingUntil = 0;
        Picks.Clear();
        (Local.Data.Role as LilWindJudgeRole)?.RefreshSelection();
        Notify("Rejected");
    }

    private static void Notify(string key) => Helpers.CreateAndShowNotification(
        MiraLocaleManager.Get("TownOfUsMira.Role.Judge" + key), Color.white,
        new Vector3(0, 1, -20), spr: LilWindAssets.JudgeIcon).AdjustNotification();

    internal static void Begin(byte a, byte b, byte defense, byte voting)
    {
        if (hud!.state == MeetingHud.MeetingStates.Discussion)
        {
            hud.discussionTimer = Options.GetDiscussionTime();
            hud.state = MeetingHud.MeetingStates.NotVoted;
        }
        Runoff = new JudgeRunoff(a, b, defense, voting);
        UsedThisGame = true;
        TouAudio.PlaySound(LilWindAssets.JudgeRunoffSound);
        pendingUntil = 0;
        Picks.Clear();
        (Local.Data.Role as LilWindJudgeRole)?.HideSelection();
        foreach (var role in CustomRoleUtils.GetActiveRolesOfType<ProsecutorRole>())
            DealerRole.RevokeProsecution(role.Player);
        ResetOtherAbilities(false);
        ResetBallots();
        foreach (var id in new[] { a, b })
        {
            var area = Area(id);
            if (!area) continue;
            var mark = UnityEngine.Object.Instantiate(area!.NameText, area.transform);
            mark.transform.localPosition = new Vector3(-0.4f, 0.25f, -5);
            mark.text = "!";
            mark.color = TownOfUsColors.Judge;
            markers.Add(mark.gameObject);
        }
    }

    private static void HideMarkers()
    {
        foreach (var marker in markers)
            if (marker) UnityEngine.Object.Destroy(marker);
        markers.Clear();
    }

    private static void ResetOtherAbilities(bool restore)
    {
        foreach (var swapper in CustomRoleUtils.GetActiveRolesOfType<SwapperRole>())
            swapper.ResetForRunoff(restore);
        Local.GetModifier<BlackmailedModifier>()?.ResetAutoVote();
        foreach (var action in MeetingButtonManager.UntargetedButtons)
        {
            if (action is JudgeRunoffButton or ProsecutorToggleButton && action.Button)
                action.Button!.gameObject.SetActive(restore && Eligible(Local.PlayerId) && action.Enabled(Local.Data.Role));
        }
    }

    private static void ResetBallots()
    {
        foreach (var area in hud!.playerStates)
        {
            area.ClearButtons();
            var player = GameData.Instance.GetPlayerById(area.PlayerId)?.Object;
            if (area.DidVote)
            {
                area.UnsetVote();
                if (player && player!.TryGetComponent<DummyBehaviour>(out var dummy) && dummy.enabled)
                    dummy.voted = false;
            }
            if (!player) continue;
            var data = player!.GetVoteData();
            data.Votes.Clear();
            data.SetRemainingVotes(Eligible(area.PlayerId) ? 1 : 0);
            if (area.AmDead) continue;
            hud.ClearVote(area.PlayerId, player!.AmOwner);
            area.ThumbsDown.enabled = false;
            area.VoteComplete = false;
        }
        hud.SkipVoteButton.ClearButtons();
        hud.SkipVoteButton.VoteComplete = false;
        hud.SkipVoteButton.gameObject.SetActive(false);
        if (Host) hud.SetDirtyBit(1U);
    }

    internal static void Cancel()
    {
        ResetBallots();
        hud!.discussionTimer = Options.GetDiscussionTime();
        Runoff = null;
        pendingUntil = 0;
        HideMarkers();
        ResetOtherAbilities(true);
        hud.SkipVoteButton.gameObject.SetActive(Eligible(Local.PlayerId));
        Patches.SkipButtonPatches.Postfix(hud);
        hud.TimerText.text = string.Empty; // Vanilla refreshes the regular timer on the next Update.
        Notify("Cancelled");
    }

    internal static bool CanVote(int target) => ControlsVoting && Time.unscaledTime >= pendingUntil &&
        target is >= 0 and < 252 && Runoff!.CanVote(Local.PlayerId, (byte)target, Eligible);

    internal static void Vote(PlayerVoteArea area)
    {
        area.ClearButtons();
        if (!CanVote(area.PlayerId)) return;
        pendingUntil = Time.unscaledTime + 3;
        JudgeRpc.Vote(Local, round, area.PlayerId);
    }

    private static bool PairValid => Candidate(Runoff!.A) && Candidate(Runoff.B);

    internal static void ValidateVote(byte voter, byte target)
    {
        if (Host && Current(round) && Runoff != null && PairValid && Runoff.CanVote(voter, target, Eligible))
            JudgeRpc.Accepted(Local, round, voter, target);
    }

    internal static void Accept(byte voter, byte target)
    {
        // Only the host clock determines whether an in-flight vote was on time.
        if (Runoff?.TryRecordVote(voter, target, Eligible, confirmed: true) != true) return;
        var player = GameData.Instance.GetPlayerById(voter).Object;
        var data = player.GetVoteData();
        data.Votes.Clear();
        data.VoteForPlayer(target);
        data.SetRemainingVotes(0);
        Area(voter)!.SetVote(target);
        if (!player.AmOwner) return;
        pendingUntil = 0;
        foreach (var area in hud!.playerStates) area.ClearButtons();
    }

    internal static void Freeze(MeetingHud meeting)
    {
        if (ControlsVoting && hud == meeting && DealerBets.IsVotingPhase)
            meeting.discussionTimer = Options.GetDiscussionTime();
    }

    internal static bool ShowTimer(MeetingHud meeting)
    {
        if (meeting != hud || Runoff == null || Runoff.Phase == JudgePhase.Resolving) return false;
        meeting.TimerText.text = MiraLocaleManager.Get("TownOfUsMira.Role.Judge" + Runoff.Phase)
            .Replace("<a>", GameData.Instance.GetPlayerById(Runoff.A)?.PlayerName)
            .Replace("<b>", GameData.Instance.GetPlayerById(Runoff.B)?.PlayerName)
            .Replace("<seconds>", Mathf.CeilToInt(Runoff.Remaining).ToString(TownOfUsPlugin.Culture));
        return true;
    }

    internal static void Prune()
    {
        if (!hud || hud != MeetingHud.Instance || resultSent) return;
        if (Picks.RemoveAll(id => !Candidate(id)) > 0)
            (Local.Data.Role as LilWindJudgeRole)?.RefreshSelection();
        if (Runoff == null) return;
        foreach (var id in Runoff.Votes.Keys.Where(id => !Eligible(id)).ToArray())
        {
            Runoff.RemoveVoter(id);
            var voter = GameData.Instance.GetPlayerById(id)?.Object;
            if (voter) voter!.GetVoteData().Votes.Clear();
        }
    }

    internal static void Update(MeetingHud meeting)
    {
        if (meeting != hud || (Runoff == null && Local.Data.Role is not LilWindJudgeRole) || !Current(round)) return;
        Prune();
        if (Runoff == null)
        {
            if (!prompted && Local.Data.Role is LilWindJudgeRole && CanPick)
            {
                prompted = true;
                Notify("Pick");
            }
            return;
        }
        if (Runoff.Phase == JudgePhase.Resolving) return;
        Freeze(meeting);
        Runoff.Tick(Time.deltaTime);
        ShowTimer(meeting);
        if (!Host) return;
        if (!PairValid)
        {
            JudgeRpc.Cancel(Local, round);
            return;
        }
        if (Runoff.Phase == JudgePhase.Defense)
        {
            if (Runoff.Remaining <= 0) JudgeRpc.Open(Local, round);
            return;
        }
        TryResolve(false);
    }

    internal static void TryResolve(bool force)
    {
        var r = Runoff;
        var token = round;
        if (!Host || !Current(token) || r?.Phase != JudgePhase.Voting) return;
        if (!PairValid)
        {
            JudgeRpc.Cancel(Local, token);
            return;
        }
        Prune();
        if (!force && !r.ShouldFinish(hud!.playerStates.Select(x => (byte)x.PlayerId).Where(Eligible))) return;
        if (!r.Resolve()) return;

        NetworkedPlayerInfo? Exiled(byte? id) => id.HasValue ? GameData.Instance.GetPlayerById(id.Value) : null;
        var votes = r.Votes.Select(v => new CustomVote(v.Key, v.Value)).ToList();
        new ProcessVotesEvent(votes, Exiled(r.Tally(Eligible).ExiledId)).InvokeEvent();
        if (!Host || !Current(token) || Runoff != r || r.Phase != JudgePhase.Resolving) return;
        if (!PairValid)
        {
            JudgeRpc.Cancel(Local, token);
            return;
        }
        Prune();
        var result = r.Tally(Eligible);
        var states = new Il2CppStructArray<MeetingHud.VoterState>(r.Votes.Count);
        int i = 0;
        foreach (var vote in r.Votes)
            states[i++] = new MeetingHud.VoterState { VoterId = vote.Key, VotedForId = vote.Value };
        resultSent = true;
        hud!.RpcVotingComplete(states, Exiled(result.ExiledId), result.Tie, false, 0);
    }

    internal static void Complete()
    {
        (Local.Data.Role as LilWindJudgeRole)?.HideSelection();
        if (!ControlsVoting) return;
        Runoff!.Resolve();
        resultSent = true;
        HideMarkers();
        hud!.TimerText.text = string.Empty;
    }
}
