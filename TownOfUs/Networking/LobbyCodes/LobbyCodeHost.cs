using AmongUs.Data;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;

namespace TownOfUs.Networking.LobbyCodes;

[HarmonyPatch]
internal static class LobbyCodeHost
{
    private static LobbyAlias? _pending;
    private static string? _active;
    private static ulong _listing;
    private static int _gameId;
    private static ulong _candidate;
    private static float? _verifyAt;
    private static int _retries;
    private static string? _regionAddress;
    private static bool _isModdedEu;
    private static TextMeshPro? _masked;
    private static int _previousLimit;

    internal static bool IsModdedEu
    {
        get
        {
            var address = ServerManager.InstanceExists ? ServerManager.Instance.CurrentRegion?.PingServer : null;
            if (address != _regionAddress)
            {
                _regionAddress = address;
                _isModdedEu = LobbyAlias.IsModdedEu(address);
            }
            return _isModdedEu;
        }
    }

    internal static bool IsHostInLobby => AmongUsClient.Instance && AmongUsClient.Instance.AmHost &&
        AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame &&
        AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined &&
        LobbyBehaviour.Instance && IsModdedEu;

    private static int CommandLength(ReadOnlySpan<char> text)
    {
        int length;
        if (text.StartsWith("/kod", StringComparison.OrdinalIgnoreCase)) length = 4;
        else if (text.StartsWith("/code", StringComparison.OrdinalIgnoreCase)) length = 5;
        else return 0;
        return text.Length == length || char.IsWhiteSpace(text[length]) ? length : 0;
    }

    // Hide the argument after typing, pasting or recalling text, without modifying the command sent.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.LateUpdate))]
    public static void MaskCommand(ChatController __instance)
    {
        var streamer = DataManager.Settings.Gameplay.StreamerMode;
        if (!streamer && _masked == null) return;
        var field = streamer ? __instance.freeChatField?.textArea : null;
        var text = field?.text ?? string.Empty;
        if (text.Contains('<')) text = text.WithoutRichText();
        var length = CommandLength(text.AsSpan().TrimStart());
        var output = length > 0 ? field?.outputText : null;
        if (_masked != output)
        {
            if (_masked != null && _masked) _masked.maxVisibleCharacters = _previousLimit;
            _masked = output;
            if (output != null && output) _previousLimit = output.maxVisibleCharacters;
        }
        if (output != null && output) output.maxVisibleCharacters = Math.Min(length, _previousLimit);
    }

    internal static bool TryCommand(string message)
    {
        var text = message.AsSpan().TrimStart();
        var length = CommandLength(text);
        if (length == 0) return false;
        var argument = text[length..].Trim().ToString();
        CheckOwner();

        if (!IsHostInLobby)
        {
            Notify("LilWindCodeHostOnly");
        }
        else if (argument == "-")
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
        else if (argument.Length == 0 && _active == null)
        {
            Notify("LilWindCodeHelp");
        }
        else if (LobbyAlias.Parse(argument.Length == 0 ? _active : argument) is not { } alias)
        {
            Notify("LilWindCodeFormat");
        }
        else
        {
            _gameId = AmongUsClient.Instance.GameId;
            _pending = alias;
            _retries = 2;
            Notify("LilWindCodePending");
            if (_active == alias.Name) Verify(alias);
            else SteamLobbyDirectory.Find(alias, (status, _) => Checked(alias, status));
        }

        return true;
    }

    private static bool StillHosting(LobbyAlias alias)
    {
        if (_pending != alias) return false;
        if (IsHostInLobby && AmongUsClient.Instance.GameId == _gameId) return true;
        CancelPending();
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

            if (id == 0 || !SteamLobbyDirectory.Publish(id, alias, _gameId))
            {
                _pending = null;
                SteamLobbyDirectory.Leave(id);
                Notify("LilWindCodeOffline");
                return;
            }

            // Steam indexes metadata asynchronously. Keep the old code until the new listing is unique.
            _candidate = id;
            _verifyAt = Time.unscaledTime + 1f;
        });
    }

    private static void Verify(LobbyAlias alias)
    {
        _verifyAt = null;
        if (!StillHosting(alias)) return;
        SteamLobbyDirectory.Find(alias, (status, room) =>
        {
            if (!StillHosting(alias)) return;
            if (status == LookupStatus.Missing && _retries-- > 0)
            {
                _verifyAt = Time.unscaledTime + 1f;
                return;
            }

            if (status == LookupStatus.Found && room == _gameId)
            {
                _pending = null;
                if (_candidate != 0)
                {
                    SteamLobbyDirectory.Leave(_listing);
                    _listing = _candidate;
                    _candidate = 0;
                    _active = alias.Name;
                    LobbyCodeDisplay.Share(alias.Name);
                }
                Notify("LilWindCodeActive");
                return;
            }

            // A failed replacement must not revoke the previous code. A confirmed conflict
            // on the active listing must also disappear from guests' room labels.
            if (_candidate == 0 && status != LookupStatus.Unavailable)
            {
                Reset();
                LobbyCodeDisplay.Share(string.Empty);
            }
            else CancelPending();
            Notify(status is LookupStatus.Conflict or LookupStatus.Found ? "LilWindCodeTaken" : "LilWindCodeOffline");
        }, _candidate != 0 ? _candidate : _listing);
    }

    private static void CancelPending()
    {
        _pending = null;
        _verifyAt = null;
        SteamLobbyDirectory.Leave(_candidate);
        _candidate = 0;
    }

    private static void Notify(string key)
    {
        if (!HudManager.InstanceExists || !PlayerControl.LocalPlayer || !PlayerControl.LocalPlayer.Data) return;
        MiscUtils.AddSystemChat(PlayerControl.LocalPlayer.Data,
            $"<color=#8BFDFD>{MiraLocaleManager.Get("SystemChatTitle")}</color>",
            MiraLocaleManager.Get(key));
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
        if (_pending != null && Time.unscaledTime >= _verifyAt) Verify(_pending);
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
        CancelPending();
        _active = null;
        _gameId = 0;
        SteamLobbyDirectory.Leave(_listing);
        _listing = 0;
    }
}
