using AmongUs.Data;
using HarmonyLib;
using InnerNet;

namespace TownOfUs.Networking.LobbyCodes;

[HarmonyPatch]
internal static class LobbyCodeHost
{
    private static LobbyAlias? _pending;
    private static string? _active;
    private static ulong _listing;
    private static int _gameId;

    internal static bool IsModdedEu => ServerManager.InstanceExists &&
        LobbyAlias.IsModdedEu(ServerManager.Instance.CurrentRegion?.PingServer);

    internal static bool IsHostInLobby => AmongUsClient.Instance && AmongUsClient.Instance.AmHost &&
        AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame &&
        AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined &&
        LobbyBehaviour.Instance && IsModdedEu;

    internal static bool TryCommand(string message)
    {
        if (!message.TrimStart().StartsWith('/')) return false;
        var args = message.Trim().Split(' ', 2, StringSplitOptions.TrimEntries);
        if (!args[0].Equals("/kod", StringComparison.OrdinalIgnoreCase) &&
            !args[0].Equals("/code", StringComparison.OrdinalIgnoreCase)) return false;

        if (!IsHostInLobby)
        {
            Notify("LilWindCodeHostOnly");
        }
        else if (args.Length == 1)
        {
            var info = _active == null ? "LilWindCodeHelp" : "LilWindCodeActive";
            Notify(_pending != null ? "LilWindCodePending" : info);
        }
        else if (args[1] == "-")
        {
            var wasActive = _active != null;
            Reset();
            if (wasActive) LobbyCodeDisplay.Share(string.Empty);
            Notify("LilWindCodeCleared");
        }
        else if (_pending != null)
        {
            Notify("LilWindCodePending");
        }
        else if (LobbyAlias.Parse(args[1]) is not { } alias)
        {
            Notify("LilWindCodeFormat");
        }
        else if (_active == alias.Name)
        {
            Notify("LilWindCodeActive");
        }
        else
        {
            _gameId = AmongUsClient.Instance.GameId;
            _pending = alias;
            Notify("LilWindCodePending");
            SteamLobbyDirectory.Find(alias, (status, _) => Checked(alias, status));
        }

        return true;
    }

    private static bool StillHosting(LobbyAlias alias)
    {
        if (_pending != alias) return false;
        if (IsHostInLobby && AmongUsClient.Instance.GameId == _gameId) return true;
        _pending = null;
        return false;
    }

    private static void Checked(LobbyAlias alias, LookupStatus status)
    {
        if (!StillHosting(alias)) return;
        if (status != LookupStatus.Missing)
        {
            _pending = null;
            Notify(status == LookupStatus.Unavailable ? "LilWindCodeOffline" : "LilWindCodeTaken");
            return;
        }

        SteamLobbyDirectory.Create(id =>
        {
            if (!StillHosting(alias))
            {
                SteamLobbyDirectory.Leave(id);
                return;
            }

            _pending = null;
            if (id == 0 || !SteamLobbyDirectory.Publish(id, alias, _gameId))
            {
                SteamLobbyDirectory.Leave(id);
                Notify("LilWindCodeOffline");
                return;
            }

            // Keep the previous alias usable until the replacement was actually published.
            var old = _listing;
            _listing = id;
            _active = alias.Name;
            SteamLobbyDirectory.Leave(old);
            LobbyCodeDisplay.Share(alias.Name);
            Notify("LilWindCodeActive");
        });
    }

    private static void Notify(string key)
    {
        if (!HudManager.InstanceExists || !PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.Data) return;
        var name = DataManager.Settings.Gameplay.StreamerMode ? "******" : _active ?? string.Empty;
        MiscUtils.AddSystemChat(PlayerControl.LocalPlayer.Data,
            $"<color=#8BFDFD>{MiraLocaleManager.Get("SystemChatTitle")}</color>",
            MiraLocaleManager.Get(key).Replace("<code>", name));
    }

    internal static void SendToNewPlayer()
    {
        if (_active != null && IsHostInLobby && AmongUsClient.Instance.GameId == _gameId)
        {
            LobbyCodeDisplay.Share(_active);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    public static void UpdateRoom(GameStartManager __instance)
    {
        CheckOwner();
        LobbyCodeDisplay.Update(__instance, _active);
    }

    internal static void CheckOwner()
    {
        if (_listing == 0 && _pending == null) return;
        var client = AmongUsClient.Instance;
        if (!client || !client.AmHost || client.GameId != _gameId) Reset();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
    public static void OnExit() => Reset();

    [HarmonyPrefix]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnDisconnected))]
    public static void OnDisconnected() => Reset();

    // CheckOwner handles a new game ID. Patching OnGameCreated crashes IL2CPP at startup.
    private static void Reset()
    {
        LobbyCodeDisplay.Clear();
        _pending = null;
        _active = null;
        _gameId = 0;
        SteamLobbyDirectory.Leave(_listing);
        _listing = 0;
    }
}
