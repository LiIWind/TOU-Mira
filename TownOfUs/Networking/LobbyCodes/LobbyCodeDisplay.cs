using AmongUs.Data;
using InnerNet;
using Reactor.Networking.Attributes;
using TMPro;

namespace TownOfUs.Networking.LobbyCodes;

internal static class LobbyCodeDisplay
{
    private static (int GameId, int HostId, string? Alias) _remote;
    private static RoomLabel? _label;

    internal static void Share(string alias)
    {
        var client = AmongUsClient.Instance;
        if (client && client.AmHost && PlayerControl.LocalPlayer)
        {
            RpcLobbyCodeChanged(PlayerControl.LocalPlayer, client.GameId, alias);
        }
    }

    [MethodRpc((uint)TownOfUsRpc.LobbyCodeChanged)]
    public static void RpcLobbyCodeChanged(PlayerControl host, int gameId, string alias)
    {
        var client = AmongUsClient.Instance;
        if (!client || client.AmHost || !host || host.OwnerId != client.HostId ||
            gameId != client.GameId || client.NetworkMode != NetworkModes.OnlineGame ||
            !LobbyCodeHost.IsModdedEu) return;

        var name = LobbyAlias.Normalize(alias);
        if (name == null && alias != string.Empty) return;
        _remote = (gameId, host.OwnerId, name);
    }

    internal static void Update(GameStartManager manager, string? localAlias)
    {
        if (localAlias == null && _remote.Alias == null && _label == null) return;
        var client = AmongUsClient.Instance;
        if (!client || client.AmHost || client.HostId != _remote.HostId || client.GameId != _remote.GameId)
        {
            _remote = default;
        }

        var alias = localAlias ?? _remote.Alias;
        var text = manager.GameRoomNameCode;
        if (_label != null && (alias == null || _label.Text != text))
        {
            _label.Restore();
            _label = null;
        }
        if (alias == null || !text || !client) return;

        _label ??= new RoomLabel(text, GameCode.IntToGameName(client.GameId));
        _label.Show(alias, DataManager.Settings.Gameplay.StreamerMode);
    }

    internal static void Clear()
    {
        _remote = default;
        _label?.Restore();
        _label = null;
    }

    // Keep the original room code usable for regular joins. Only the displayed text changes.
    private sealed class RoomLabel(TextMeshPro text, string code)
    {
        private readonly bool _autoSize = text.enableAutoSizing;
        private readonly bool _wrap = text.enableWordWrapping;
        private readonly float _size = text.fontSize;
        private readonly float _min = text.fontSizeMin;
        private readonly float _max = text.fontSizeMax;
        private string? _alias;
        private string _pair = string.Empty;

        internal TextMeshPro Text { get; } = text;

        internal void Show(string alias, bool hidden)
        {
            if (alias != _alias)
            {
                _alias = alias;
                _pair = alias == code ? code : $"{alias} · {code}";
                Text.enableWordWrapping = false;
                Text.enableAutoSizing = true;
                Text.fontSizeMax = _autoSize ? _max : _size;
                Text.fontSizeMin = Math.Min(_min, _size * 0.25f);
            }

            var value = hidden ? "******" : _pair;
            if (Text.text != value) Text.text = value;
        }

        internal void Restore()
        {
            if (!Text) return;
            Text.enableWordWrapping = _wrap;
            Text.enableAutoSizing = _autoSize;
            Text.fontSize = _size;
            Text.fontSizeMin = _min;
            Text.fontSizeMax = _max;
            if (Text.text == _pair || Text.text == "******")
            {
                Text.text = DataManager.Settings.Gameplay.StreamerMode ? "******" : code;
            }
        }
    }
}
