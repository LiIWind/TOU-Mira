using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TownOfUs.Modules;
using TownOfUs.Roles.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Networking;

internal enum LoopAction : byte { Save, Return, Sync, PauseCooldown, ResumeCooldown }
internal enum LoopReason : byte { Saved, Manual, Lethal, Expired, Cancelled, SyncActive, SyncIdle, SyncPaused }
internal enum LoopAttack : byte { Ambush, Ghost }
internal enum LoopResult : byte { Kill, Denied, Returned }

public static class LooperRpcs
{
    private static int sent;
    private static int received;

    internal static void Reset() => sent = received = 0;

    private static bool CurrentHost(PlayerControl host) =>
        host && host.IsHost() && (TutorialManager.InstanceExists || host.OwnerId == AmongUsClient.Instance.HostId);

    [MethodRpc((uint)TownOfUsRpc.LooperRequest, LocalHandling = RpcLocalHandling.After)]
    public static void RpcLooperRequest(PlayerControl actor, int round, int revision, int request, int save, byte action)
    {
        if (!PlayerControl.LocalPlayer.IsHost() || !actor || action > (byte)LoopAction.ResumeCooldown) return;
        var owner = GameData.Instance?.GetPlayerById(actor.PlayerId)?.Object;
        if (owner && owner == actor && owner!.OwnerId == actor.OwnerId)
            LooperSession.Handle(actor, round, revision, request, save, (LoopAction)action);
    }

    [MethodRpc((uint)TownOfUsRpc.LooperStateChanged, LocalHandling = RpcLocalHandling.After)]
    public static void RpcLooperStateChanged(PlayerControl host, byte id, int round, int revision, int save,
        int request, byte reason, int uses, float remaining, Vector2 position, byte attacker, bool reset)
    {
        if (CurrentHost(host) && reason <= (byte)LoopReason.SyncPaused && LooperSession.Current(round))
            LooperSession.Receive(id, revision, save, request, (LoopReason)reason, uses, remaining, position, attacker, reset);
    }

    internal static bool Resolve(PlayerControl source, PlayerControl target, LoopAttack kind, bool succeeded)
    {
        if (target.Data.Role is not LooperRole) return false;
        if (PlayerControl.LocalPlayer.IsHost())
        {
            var result = !succeeded ? LoopResult.Denied :
                LooperSession.TryInterceptLethal(source, target, false) ? LoopResult.Returned : LoopResult.Kill;
            RpcLooperDirectKill(PlayerControl.LocalPlayer, source.PlayerId, target.PlayerId, (byte)kind,
                (byte)result, ++sent, LooperSession.Round);
        }
        return true;
    }

    [MethodRpc((uint)TownOfUsRpc.LooperDirectKill, LocalHandling = RpcLocalHandling.After)]
    public static void RpcLooperDirectKill(PlayerControl host, byte sourceId, byte targetId,
        byte kind, byte result, int decision, int round)
    {
        if (!CurrentHost(host) || !LooperSession.Current(round) || decision <= received ||
            kind > (byte)LoopAttack.Ghost || result > (byte)LoopResult.Returned) return;
        received = decision;
        var source = GameData.Instance.GetPlayerById(sourceId)?.Object;
        var target = GameData.Instance.GetPlayerById(targetId)?.Object;
        if (!source || !target || !LooperSession.Alive(target!) || result == (byte)LoopResult.Returned) return;
        if (kind == (byte)LoopAttack.Ambush && source!.Data.Role is AmbusherRole)
            AmbusherRole.FinishAmbush(source, target!, result == (byte)LoopResult.Kill
                ? MurderResultFlags.Succeeded : MurderResultFlags.FailedError);
        else if (kind == (byte)LoopAttack.Ghost && result == (byte)LoopResult.Kill && source!.HasDied())
            CustomTouMurderRpcs.FinishGhost(source!, target!);
    }
}
