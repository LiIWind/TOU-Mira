using AmongUs.GameOptions;
using TownOfUs.Roles;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules.DraftMode;

/// <summary>The host updates the balance. Other clients keep a copy in case the host leaves.</summary>
internal static class DraftFairness
{
    private static readonly Dictionary<int, (float Balance, bool LastKiller)> History = [];
    private static readonly Dictionary<(string Account, string Name), int> PreviousOwners = [];
    private static readonly Dictionary<string, int?> AccountOwners = [];
    private static readonly Dictionary<int, (int OwnerId, float Weight, double Priority)> Slots = [];
    private static int? _gameId;

    internal static void Reset()
    {
        History.Clear();
        PreviousOwners.Clear();
        AccountOwners.Clear();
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
        MatchPlayers(players);
        foreach (var player in players)
        {
            var (balance, lastKiller) = History.GetValueOrDefault(player.OwnerId);
            // One fewer killer game gives four times the odds. Keep repeats possible,
            // but discount the previous game's killers even when the totals are tied.
            var weight = MathF.Pow(4f, Math.Clamp(balance, -2f, 2f)) * (lastKiller ? 0.35f : 1f);
            // Exponential draws give a weighted permutation without replacement. Keep
            // the same draw through shuffles, simultaneous turns and changes in demand.
            var priority = -Math.Log(Math.Max(1e-7, Random.value)) / weight;
            Slots[playerSlots[player.PlayerId]] = (player.OwnerId, weight, priority);
        }
    }

    private static void MatchPlayers(IReadOnlyList<PlayerControl> players)
    {
        // PlayerId can change on Play Again. Keep the connection's balance even when another
        // window on the same account joins or leaves. Only use identity to recover a reconnect.
        var profiles = players.ToLookup(p => (p.Data.Puid ?? string.Empty, p.Data.PlayerName ?? string.Empty));
        var accounts = players.ToLookup(p => p.Data.Puid);
        foreach (var player in players)
        {
            var id = player.Data.Puid ?? string.Empty;
            var name = player.Data.PlayerName ?? string.Empty;
            var owner = player.OwnerId;
            // Once an account has been shared, its ID alone cannot distinguish the two windows.
            if (accounts[id].Count() > 1) AccountOwners[id] = null;
            if (!string.IsNullOrWhiteSpace(name) && profiles[(id, name)].Count() == 1)
            {
                if (PreviousOwners.TryGetValue((id, name), out var previous)) Recover(owner, previous);
                PreviousOwners[(id, name)] = owner;
            }

            if (string.IsNullOrWhiteSpace(id)) continue;
            if (AccountOwners.TryGetValue(id, out var last))
            {
                if (!last.HasValue) continue;
                Recover(owner, last.Value);
            }
            AccountOwners[id] = owner;
        }
    }

    private static void Recover(int owner, int previous)
    {
        if (owner != previous && !History.ContainsKey(owner) && AmongUsClient.Instance.GetClient(previous) == null &&
            History.Remove(previous, out var credit)) History[owner] = credit;
    }

    internal static Dictionary<int, (float Balance, bool LastKiller)> Snapshot()
    {
        if (_gameId != AmongUsClient.Instance.GameId) return [];
        return History.Where(entry => AmongUsClient.Instance.GetClient(entry.Key) != null)
            .ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    internal static void Receive(int gameId, Dictionary<int, (float Balance, bool LastKiller)> balances)
    {
        if (_gameId != gameId)
        {
            Reset();
            _gameId = gameId;
        }
        foreach (var (owner, credit) in balances) History[owner] = credit;
        MatchPlayers(PlayerControl.AllPlayerControls.ToArray()
            .Where(p => p != null && p.Data != null && !p.Data.Disconnected && balances.ContainsKey(p.OwnerId)).ToList());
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
            var key = Slots[state.SlotNumber].OwnerId;
            var wasKiller = killers.Contains(state.SlotNumber);
            var balance = History.GetValueOrDefault(key).Balance + share - (wasKiller ? 1f : 0f);
            History[key] = (balance, wasKiller);
        }
    }
}
