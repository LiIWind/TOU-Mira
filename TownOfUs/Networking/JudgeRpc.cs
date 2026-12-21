using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TownOfUs.Modules;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Crewmate;

namespace TownOfUs.Networking;

public static class JudgeRpc
{
    [MethodRpc((uint)TownOfUsRpc.JudgeRequest, LocalHandling = RpcLocalHandling.After)]
    public static void Request(PlayerControl judge, int round, byte a, byte b)
    {
        if (!AmongUsClient.Instance.AmHost || !JudgeMeeting.Current(round) || JudgeMeeting.ControlsVoting) return;
        if (!JudgeMeeting.Available(judge) || !JudgeRunoff.CanStart(judge.PlayerId, a, b, JudgeMeeting.Candidate))
        {
            Rejected(PlayerControl.LocalPlayer, round, judge.PlayerId);
            return;
        }
        var options = OptionGroupSingleton<JudgeOptions>.Instance;
        Begin(PlayerControl.LocalPlayer, round, a, b, (byte)options.DefenseDuration, (byte)options.VoteDuration);
    }

    [MethodRpc((uint)TownOfUsRpc.JudgeRejected, LocalHandling = RpcLocalHandling.After)]
    public static void Rejected(PlayerControl host, int round, byte judgeId)
    {
        if (!host.IsHost() || !JudgeMeeting.Current(round)) return;
        if (PlayerControl.LocalPlayer.PlayerId == judgeId && !JudgeMeeting.UsedThisGame) JudgeMeeting.Reject();
    }

    [MethodRpc((uint)TownOfUsRpc.JudgeBegin, LocalHandling = RpcLocalHandling.After)]
    public static void Begin(PlayerControl host, int round, byte a, byte b, byte defense, byte voting)
    {
        if (!host.IsHost() || !JudgeMeeting.CanBegin(round)) return;
        if (!JudgeMeeting.UsedThisGame && a != b && a < 252 && b < 252)
            JudgeMeeting.Begin(a, b, defense, voting);
    }

    [MethodRpc((uint)TownOfUsRpc.JudgeOpenVoting, LocalHandling = RpcLocalHandling.After)]
    public static void Open(PlayerControl host, int round)
    {
        if (!host.IsHost() || !JudgeMeeting.Current(round)) return;
        JudgeMeeting.Runoff?.OpenVoting();
    }

    [MethodRpc((uint)TownOfUsRpc.JudgeVote, LocalHandling = RpcLocalHandling.After)]
    public static void Vote(PlayerControl voter, int round, byte target)
    {
        if (AmongUsClient.Instance.AmHost && JudgeMeeting.Current(round))
            JudgeMeeting.ValidateVote(voter.PlayerId, target);
    }

    [MethodRpc((uint)TownOfUsRpc.JudgeVoteAccepted, LocalHandling = RpcLocalHandling.After)]
    public static void Accepted(PlayerControl host, int round, byte voter, byte target)
    {
        if (!host.IsHost() || !JudgeMeeting.Current(round)) return;
        JudgeMeeting.Accept(voter, target);
    }

    [MethodRpc((uint)TownOfUsRpc.JudgeCancel, LocalHandling = RpcLocalHandling.After)]
    public static void Cancel(PlayerControl host, int round)
    {
        if (!host.IsHost() || !JudgeMeeting.Current(round)) return;
        if (JudgeMeeting.ControlsVoting) JudgeMeeting.Cancel();
    }
}
