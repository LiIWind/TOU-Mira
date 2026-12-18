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
    private static readonly Dictionary<int, (uint NetId, string? Version)> Versions = [];
    private static int _hostId;

    internal static void BeginLobby()
    {
        Versions.Clear();
        _hostId = AmongUsClient.Instance ? AmongUsClient.Instance.HostId : -1;
    }

    // The join announcement is broadcast to every peer. Keep it even before we become host.
    internal static void Remember(PlayerControl player, Dictionary<byte, string> list)
    {
        Versions[player.OwnerId] = (player.NetId, list.GetValueOrDefault(VersionKey));
    }

    internal static void CheckHostChange()
    {
        var client = AmongUsClient.Instance;
        if (!client || client.HostId == _hostId || client.HostId < 0 || !LobbyBehaviour.Instance ||
            !PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.Data || !HudManager.InstanceExists)
        {
            return;
        }

        var previousHost = _hostId;
        _hostId = client.HostId;
        if (previousHost < 0)
        {
            return;
        }

        if (!client.AmHost)
        {
            // The new host may have joined after us.
            Patches.PlayerJoinPatch.SendModInfo();
            return;
        }

        // A peer who joined before us may never have sent us its mod list.
        foreach (var player in PlayerControl.AllPlayerControls.ToArray())
        {
            if (!player || player.AmOwner || player.OwnerId < 0 || (player.Data && player.Data.Disconnected))
            {
                continue;
            }

            if (player.Data && Versions.TryGetValue(player.OwnerId, out var saved) && saved.NetId == player.NetId)
            {
                CheckAndKick(player, saved.Version);
            }
            else
            {
                Coroutines.Start(CoCheckUnknownPeer(LobbyBehaviour.Instance, player, player.OwnerId, player.NetId));
            }
        }
    }

    private static IEnumerator CoCheckUnknownPeer(LobbyBehaviour lobby, PlayerControl player, int ownerId, uint netId)
    {
        // Allow peers to observe the new host and resend their mod lists first.
        yield return new WaitForSeconds(2f);
        if (!lobby || lobby != LobbyBehaviour.Instance || !AmongUsClient.Instance || !AmongUsClient.Instance.AmHost ||
            !PlayerControl.LocalPlayer || !player || player.AmOwner || player.OwnerId != ownerId ||
            player.NetId != netId || !player.Data || player.Data.Disconnected ||
            (Versions.TryGetValue(ownerId, out var saved) && saved.NetId == netId))
        {
            yield break;
        }

        // Older builds already compare this message locally, even if they never resend a mod list.
        // Silence alone must never start a kick.
        RpcLilWindVersionMismatch(PlayerControl.LocalPlayer, player.PlayerId, TownOfUsPlugin.LilWindVersion);
    }

    /// <summary>
    ///     Host side: returns true and starts the kick when the player has a different version (or none).
    /// </summary>
    internal static bool CheckAndKick(PlayerControl client, string? clientVersion)
    {
        if (client == null || client.AmOwner || !AmongUsClient.Instance || !AmongUsClient.Instance.AmHost)
        {
            return false;
        }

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
        Coroutines.Start(CoKick(client, client.OwnerId));
        return true;
    }

    private static IEnumerator CoKick(PlayerControl player, int clientId)
    {
        yield return new WaitForSeconds(KickDelay);

        if (!AmongUsClient.Instance || !AmongUsClient.Instance.AmHost)
        {
            yield break;
        }

        if (player && player.OwnerId == clientId && player.Data && !player.Data.Disconnected &&
            Versions.TryGetValue(clientId, out var current) && current.NetId == player.NetId &&
            current.Version != TownOfUsPlugin.LilWindVersion)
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

        if (string.IsNullOrWhiteSpace(hostVersion) || hostVersion == TownOfUsPlugin.LilWindVersion)
        {
            return;
        }

        AmongUsClient.Instance.LastCustomDisconnect = MiraLocaleManager.Get("LilWindVersionDisconnect")
            .Replace("<playerVersion>", TownOfUsPlugin.LilWindVersion)
            .Replace("<hostVersion>", hostVersion);
        AmongUsClient.Instance.ExitGame(DisconnectReasons.Custom);
    }
}
