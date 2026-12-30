using AmongUs.GameOptions;
using TownOfUs.Roles;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules.DraftMode;

/// <summary>Host-only history for the current lobby. The public pick order stays random.</summary>
internal static class DraftFairness
{
    private static readonly Dictionary<string, (float Balance, bool LastKiller)> History = [];
    private static readonly Dictionary<int, (string Key, float Weight, double Priority)> Slots = [];
    private static int? _gameId;

    internal static void Reset()
    {
        History.Clear();
        Slots.Clear();
        _gameId = null;
    }

    internal static void Begin(IReadOnlyList<PlayerControl> players, Dictionary<byte, int> playerSlots)
    {
        var gameId = AmongUsClient.Instance.GameId;
        if (_gameId != gameId)
        {
            Reset();
            _gameId = gameId;
        }

        Slots.Clear();
        foreach (var player in players)
        {
            var key = PlayerKey(player, players);
            var (balance, lastKiller) = History.GetValueOrDefault(key);
            // One fewer killer game gives four times the odds. Keep repeats possible,
            // but discount the previous game's killers even when the totals are tied.
            var weight = MathF.Pow(4f, Math.Clamp(balance, -2f, 2f)) * (lastKiller ? 0.35f : 1f);
            // Exponential draws give a weighted permutation without replacement. Keep
            // the same draw through shuffles, simultaneous turns and changes in demand.
            var priority = -Math.Log(Math.Max(1e-7, Random.value)) / weight;
            Slots[playerSlots[player.PlayerId]] = (key, weight, priority);
        }
    }

    private static string PlayerKey(PlayerControl player, IReadOnlyList<PlayerControl> players)
    {
        // Multiple local clients can share an account. PlayerId can change on Play Again.
        var id = player.Data.Puid;
        if (!string.IsNullOrWhiteSpace(id) && players.Count(p => p.Data.Puid == id) == 1)
        {
            return "id:" + id;
        }

        var name = player.Data.PlayerName;
        return players.Count(p => p.Data.PlayerName == name) == 1 ? "name:" + name : "client:" + player.OwnerId;
    }

    internal static double Priority(int slot) => Slots[slot].Priority;
    internal static float Weight(int slot) => Slots[slot].Weight;

    internal static bool IsKiller(RoleAlignment alignment) =>
        alignment == RoleAlignment.NeutralKilling || DraftRolePool.Impostor.Contains(alignment);

    internal static void Record(IReadOnlyList<DraftSlotState> applied)
    {
        if (applied.Count == 0 || _gameId != AmongUsClient.Instance.GameId) return;

        var killers = applied.Where(state =>
                MiscUtils.GetRegisteredRole((RoleTypes)state.ChosenRoleId) is { } role && IsKiller(role.GetRoleAlignment()))
            .Select(state => state.SlotNumber).ToHashSet();
        // Credit only the games a player actually joined. A double-seat role is still
        // one player, and declining a killer card does not spend the player's credit.
        var share = (float)killers.Count / applied.Count;
        foreach (var state in applied)
        {
            var key = Slots[state.SlotNumber].Key;
            var wasKiller = killers.Contains(state.SlotNumber);
            var balance = History.GetValueOrDefault(key).Balance + share - (wasKiller ? 1f : 0f);
            History[key] = (balance, wasKiller);
        }
    }
}
