using System.Collections;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;

namespace TownOfUs.Networking;

/// <summary>
///     Checks that a player joining the lobby has the same Lil Wind version as the host.
///     The joining player sends their version with the mod list (<see cref="SendClientModInfoRpc"/>).
/// </summary>
public static class LilWindVersionCheck
{
    /// <summary>
    ///     Key in the mod list dictionary that holds the Lil Wind version.
    /// </summary>
    public const byte VersionKey = byte.MaxValue;

    private const float KickDelay = 2f;

    /// <summary>
    ///     Host side: returns true and starts the kick when the player has a different version (or none).
    /// </summary>
    internal static bool CheckAndKick(PlayerControl client, Dictionary<byte, string> list)
    {
        if (client == null || client.AmOwner || !AmongUsClient.Instance || !AmongUsClient.Instance.AmHost)
        {
            return false;
        }

        list.TryGetValue(VersionKey, out var clientVersion);
        if (clientVersion == TownOfUsPlugin.LilWindVersion)
        {
            return false;
        }

        var shownVersion = string.IsNullOrEmpty(clientVersion) ? "?" : clientVersion;
        Error($"{client.Data.PlayerName} has Lil Wind {shownVersion}, host has {TownOfUsPlugin.LilWindVersion}. Kicking.");

        var msg = MiraLocaleManager.Get("LilWindVersionKickMessage")
            .Replace("<player>", client.Data.PlayerName)
            .Replace("<playerVersion>", shownVersion)
            .Replace("<hostVersion>", TownOfUsPlugin.LilWindVersion);
        MiscUtils.AddFakeChat(PlayerControl.LocalPlayer.Data,
            $"<color=#D53F42>{MiraLocaleManager.Get("SystemChatTitle")}</color>", msg, true, altColors: true);

        // Tell the player why, so they leave with a readable message. Older versions don't know this RPC,
        // so the host also kicks them after a short delay.
        RpcLilWindVersionMismatch(PlayerControl.LocalPlayer, client.PlayerId, TownOfUsPlugin.LilWindVersion);
        Coroutines.Start(CoKick(client.OwnerId));
        return true;
    }

    private static IEnumerator CoKick(int clientId)
    {
        yield return new WaitForSeconds(KickDelay);

        if (!AmongUsClient.Instance || !AmongUsClient.Instance.AmHost)
        {
            yield break;
        }

        var stillHere = AmongUsClient.Instance.allClients.ToArray().Any(c => c.Id == clientId);
        if (stillHere)
        {
            AmongUsClient.Instance.KickPlayer(clientId, false);
        }
    }

    [MethodRpc((uint)TownOfUsRpc.LilWindVersionMismatch)]
    public static void RpcLilWindVersionMismatch(PlayerControl host, byte targetId, string hostVersion)
    {
        if (!host.IsHost() || PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.PlayerId != targetId)
        {
            return;
        }

        if (hostVersion == TownOfUsPlugin.LilWindVersion)
        {
            return;
        }

        AmongUsClient.Instance.LastCustomDisconnect = MiraLocaleManager.Get("LilWindVersionDisconnect")
            .Replace("<playerVersion>", TownOfUsPlugin.LilWindVersion)
            .Replace("<hostVersion>", hostVersion);
        AmongUsClient.Instance.ExitGame(DisconnectReasons.Custom);
    }
}
