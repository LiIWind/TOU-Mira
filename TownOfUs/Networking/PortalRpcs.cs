using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Modules.Portals;
using UnityEngine;

namespace TownOfUs.Networking;

public static class PortalRpcs
{
    [MethodRpc((uint)TownOfUsRpc.PortalRequestPlace, LocalHandling = RpcLocalHandling.After)]
    public static void RpcPortalRequestPlace(PlayerControl owner, int round, int expectedRevision,
        int requestId, byte endpoint, Vector2 feet) =>
        PortalRuntime.Request(owner, round, expectedRevision, requestId, endpoint, feet);

    [MethodRpc((uint)TownOfUsRpc.PortalConfirmState, LocalHandling = RpcLocalHandling.After)]
    public static void RpcPortalConfirmState(PlayerControl host, byte ownerId, int round, int revision,
        int requestId, bool accepted, byte stage, Vector2 aFeet, Vector2 bFeet)
    {
        if (host && host.IsHost())
            PortalRuntime.Confirm(ownerId, round, revision, requestId, accepted, (PortalRules.Stage)stage, aFeet, bFeet);
    }
}
