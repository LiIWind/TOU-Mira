using System.Collections;
using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using Reactor.Utilities;
using TownOfUs.Options;
using TownOfUs.Roles;
using TownOfUs.Roles.Other;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TownOfUs.Modules.DraftMode;

public static class DraftEngine
{
    private const float SubmissionGrace = 2f;
    private const float ReadyResendDelay = 2.5f;
    private const float MinReofferWindow = 5f;
    private const float MaxRecapWait = 10f;

    // The cards need about this long to appear. The player gets the full time after that.
    private const float CardRevealTime = 1f;
    private const float OptionalHostileOfferChance = 0.5f;
    private const float DiversityPenalty = 0.3f;

    private static readonly Dictionary<int, DraftCopy> Picked = [];
    private static readonly Dictionary<int, List<ushort>> Offers = [];
    private static readonly Dictionary<int, HashSet<ushort>> Seen = [];
    private static readonly Dictionary<int, int> ShufflesUsed = [];
    private static readonly Dictionary<int, float> AnnouncedAt = [];
    private static readonly HashSet<int> Resent = [];
    private static readonly Dictionary<int, DraftSpreadOffer> SpreadOffers = [];
    private static readonly Dictionary<ushort, RoleBehaviour?> Roles = [];

    private static List<DraftCopy> _basePool = [];
    private static List<DraftCopy> _pool = [];
    private static DraftPlan _plan = null!;
    private static bool _running;
    private static int _session;
    private static int _turn;
    private static int _doubleDraftCrewSlotsRemaining;

    public static bool IsRunning => _running;

    private static RoleOptions Opts => OptionGroupSingleton<RoleOptions>.Instance;

    private static RoleBehaviour? RoleOf(ushort id)
    {
        if (!Roles.TryGetValue(id, out var role))
        {
            Roles[id] = role = MiscUtils.GetRegisteredRole((RoleTypes)id);
        }

        return role;
    }

    private static bool Active(int session) => _running && _session == session && DraftManager.IsDraftActive && IsHostInLobby();

    private static bool IsHostInLobby()
    {
        var client = AmongUsClient.Instance;
        return client && client.AmHost && client.GameState == InnerNet.InnerNetClient.GameStates.Joined && PlayerControl.LocalPlayer;
    }

    /// <summary>
    /// Starts the draft. Host only.
    /// </summary>
    /// <returns>False if the enabled roles cannot fill every seat. Players would silently end up as plain Crewmates.</returns>
    public static bool Start(List<PlayerControl> players)
    {
        if (!AmongUsClient.Instance.AmHost) return false;

        players = players
            .Where(p => p != null && p.Data != null && !p.Data.Disconnected &&
                       !SpectatorRole.TrackedSpectators.Contains(p.GetBestPlayerDenomination()))
            .ToList();

        Stop();
        _basePool = DraftRolePool.Build();
        Roles.Clear();
        _plan = DraftPlan.Create(players.Count, _basePool);
        if (players.Count == 0 || !_plan.CanComplete([], _basePool) || !_plan.HasRequestedImpostors)
        {
            MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Error,
                $"[DraftEngine] {_basePool.Count} enabled roles cannot fill the draft for {players.Count} players");
            return false;
        }

        var slots = Enumerable.Range(1, players.Count).OrderBy(_ => Random.value).ToList();
        var playerSlots = new Dictionary<byte, int>();
        for (var i = 0; i < players.Count; i++)
        {
            playerSlots[players[i].PlayerId] = slots[i];
        }

        _pool = [.. _basePool];
        _turn = 0;
        _doubleDraftCrewSlotsRemaining = 0;
        _running = true;

        DraftFairness.Begin(players, playerSlots);
        DraftManager.Begin(playerSlots);
        DraftNetworkHelper.BroadcastStart(playerSlots);
        Coroutines.Start(Run(_session));
        return true;
    }

    /// <summary>
    /// Stops the draft without telling anyone, because the lobby is gone.
    /// </summary>
    public static void Abort() => Stop();

    public static void Cancel()
    {
        Stop();
        DraftNetworkHelper.BroadcastCancelDraft();
    }

    public static void OnPick(byte playerId, int index, ushort roleId)
    {
        if (!_running) return;

        var state = DraftManager.GetStateForPlayer(playerId);
        if (state is not { IsPickingNow: true, HasPicked: false } || !Offers.TryGetValue(state.SlotNumber, out var offer)) return;

        var slot = state.SlotNumber;
        if (roleId == 0 && index == offer.Count && Opts.ShowRandomOption)
        {
            Commit(slot, RandomPick(slot, offer), false);
            return;
        }

        if (index < 0 || index >= offer.Count || offer[index] != roleId)
        {
            Announce(slot);
            return;
        }

        var copy = _pool.FirstOrDefault(x => x.RoleId == roleId);
        if (copy == null)
        {
            Offer(slot);
            return;
        }

        Commit(slot, copy, false);
    }

    /// <summary>
    /// The Random card: any enabled role of the factions on the player's cards, not just the cards themselves.
    /// Crew cards give any Crewmate role, Impostor cards any Impostor role, and Crewmate and Neutral cards either.
    /// Only roles that keep the draft possible count, so a faction that is full (like the last allowed Neutral
    /// taken) cannot come up.
    /// </summary>
    private static DraftCopy? RandomPick(int slot, List<ushort> offer)
    {
        var factions = offer
            .Select(id => _pool.FirstOrDefault(copy => copy.RoleId == id))
            .Where(copy => copy != null)
            .Select(copy => FactionOf(copy!.Alignment))
            .ToHashSet();

        // Roles on another player's cards at the same time stay theirs, unless nothing else is left.
        foreach (var respectReserved in new[] { true, false })
        {
            var choices = Legal(slot, respectReserved)
                .Where(copy => factions.Count == 0 || factions.Contains(FactionOf(copy.Alignment)))
                .ToList();
            if (choices.Count > 0)
            {
                return choices[Random.RandomRangeInt(0, choices.Count)];
            }
        }

        return Choose(Offerable(slot), 1).FirstOrDefault() ?? GetFallback();
    }

    private static DraftFaction FactionOf(RoleAlignment alignment)
    {
        if (DraftPlan.IsFaction(alignment, DraftFaction.Impostor)) return DraftFaction.Impostor;
        return DraftPlan.IsFaction(alignment, DraftFaction.Neutral) ? DraftFaction.Neutral : DraftFaction.Crewmate;
    }

    public static void RequestShuffle(byte playerId)
    {
        if (!_running) return;

        var state = DraftManager.GetStateForPlayer(playerId);
        if (state is not { IsPickingNow: true, HasPicked: false }) return;

        // Like a late card click: once the time is up only the auto-pick is left, and a shuffle must not restart the turn.
        if (state.TimeLeft <= 0f) return;

        var slot = state.SlotNumber;
        if (ShufflesUsed.GetValueOrDefault(slot) >= Opts.ShufflesPerPlayer)
        {
            // The player's cards are locked until they get an answer.
            Announce(slot);
            return;
        }

        ShufflesUsed[slot] = ShufflesUsed.GetValueOrDefault(slot) + 1;
        ResetTimer(slot);
        Offer(slot, isShuffle: true);
    }

    private static void ResetTimer(int slot)
    {
        DraftManager.GetStateForSlot(slot)?.TimeLeft = DraftManager.TurnDuration + CardRevealTime;
    }

    private static void Stop()
    {
        _session++;
        _running = false;
        Picked.Clear();
        Offers.Clear();
        Seen.Clear();
        ShufflesUsed.Clear();
        AnnouncedAt.Clear();
        Resent.Clear();
        SpreadOffers.Clear();
        _doubleDraftCrewSlotsRemaining = 0;
    }

    private static IEnumerator Run(int session)
    {
        var concurrency = Math.Clamp(Opts.ConcurrentPicks, 1, 2);
        while (Active(session))
        {
            if (CancelIfSomeoneLeft()) yield break;
            var pending = DraftManager.States.Where(s => !s.HasPicked).Select(s => s.SlotNumber).OrderBy(x => x).ToList();
            if (pending.Count == 0) break;

            _turn++;
            var batch = pending.Take(concurrency).ToList();
            var forcedCrewSlots = pending
                .TakeLast(Math.Min(_doubleDraftCrewSlotsRemaining, pending.Count))
                .ToHashSet();
            var picks = Picked.Values.ToList();
            var canOfferNeutralKiller = _pool.Any(copy =>
                copy.Alignment == RoleAlignment.NeutralKilling && IsLegal(copy, picks));
            var spreadOffers = _plan.AssignSpreadOffers(picks,
                pending.Where(slot => !forcedCrewSlots.Contains(slot)), canOfferNeutralKiller);
            foreach (var slot in batch)
            {
                SpreadOffers.Remove(slot);
                if (forcedCrewSlots.Contains(slot))
                {
                    SpreadOffers[slot] = new DraftSpreadOffer(DraftFaction.Crewmate, true);
                }
                else if (spreadOffers.TryGetValue(slot, out var spreadOffer))
                {
                    SpreadOffers[slot] = spreadOffer;
                }
            }

            // Reserve enough choices for the other players in this batch before dealing any cards.
            foreach (var slot in batch)
            {
                Seen[slot] = [];
                ResetTimer(slot);
                Offer(slot);
            }

            yield return Wait(batch, session);
            yield return new WaitForSeconds(0.5f);
        }

        if (Active(session))
        {
            if (DraftManager.States.Count == 0)
            {
                Cancel();
                yield break;
            }

            Finish();
        }
        else if (_session == session)
        {
            _running = false;
        }
    }

    private static IEnumerator Wait(List<int> batch, int session)
    {
        while (Active(session) && batch.Any(IsOpen))
        {
            if (CancelIfSomeoneLeft()) yield break;
            foreach (var slot in batch.Where(IsOpen).ToList())
            {
                var state = DraftManager.GetStateForSlot(slot);
                if (Offers[slot].Count == 0)
                {
                    AutoPick(slot);
                }
                else if (state.TimeLeft <= 0f)
                {
                    // A pick made in the last moment may still be on its way.
                    if (DraftManager.IsBot(state.PlayerId) || state.TimeOverdue >= SubmissionGrace)
                    {
                        AutoPick(slot);
                    }
                }
                else if (!state.IsPickerReady && Time.time - AnnouncedAt[slot] > ReadyResendDelay && Resent.Add(slot))
                {
                    Announce(slot);
                }
            }

            yield return null;
        }
    }

    private static bool IsOpen(int slot) => DraftManager.GetStateForSlot(slot) is { HasPicked: false };

    /// <summary>
    /// A player who leaves in the middle of the draft cancels it for everyone, and the host starts a new one.
    /// </summary>
    /// <returns>True if the draft was cancelled.</returns>
    private static bool CancelIfSomeoneLeft()
    {
        var gone = DraftManager.States.FirstOrDefault(s => DraftManager.IsPlayerGone(s.PlayerId));
        if (gone == null)
        {
            return false;
        }

        var name = MiscUtils.PlayerById(gone.PlayerId)?.Data?.PlayerName;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = GameData.Instance ? GameData.Instance.GetPlayerById(gone.PlayerId)?.PlayerName : null;
        }

        MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Info,
            $"[DraftEngine] Player {gone.PlayerId} ({name}) left, cancelling the draft");

        Cancel();
        var message = string.IsNullOrWhiteSpace(name)
            ? MiraLocaleManager.Get("TouDraftSomeoneLeftNotif", "A player left the draft. The draft was cancelled.")
            : MiraLocaleManager.Get("TouDraftPlayerLeftNotif", "<player> left the draft. The draft was cancelled.")
                .Replace("<player>", name);
        DraftRpcs.RpcCreateNotif(PlayerControl.LocalPlayer, $"<b>{message}</b>");
        return true;
    }

    private static void Take(DraftCopy copy)
    {
        var index = _pool.FindIndex(x => x.RoleId == copy.RoleId);
        if (index >= 0)
        {
            _pool.RemoveAt(index);
        }

        _pool.RemoveAll(x => Clashes(copy.RoleId, x.RoleId));
    }

    private static bool Clashes(ushort a, ushort b)
    {
        return a != b && RoleOf(a) is { } roleA && RoleOf(b) is { } roleB && MiscUtils.AreRolesExclusive(roleA, roleB);
    }

    private static IEnumerable<DraftCopy> Without(params DraftCopy[] taken)
    {
        var skipped = new HashSet<ushort>();
        foreach (var x in _pool)
        {
            if (taken.Any(t => t.RoleId == x.RoleId && skipped.Add(t.RoleId)))
            {
                continue;
            }

            if (!taken.Any(t => Clashes(t.RoleId, x.RoleId)))
            {
                yield return x;
            }
        }
    }

    private static bool IsLegal(DraftCopy copy, List<DraftCopy> picks)
    {
        return _plan.CanComplete([.. picks, copy], Without(copy));
    }

    private static List<DraftCopy> Legal(int slot, bool respectReserved)
    {
        var concurrent = Offers.Where(o => o.Key != slot).SelectMany(o => o.Value).ToList();
        var picks = Picked.Values.ToList();
        return _pool.GroupBy(x => x.RoleId)
            .Where(g => !respectReserved || g.Count() > concurrent.Count(id => id == g.Key))
            .Select(g => g.First())
            .Where(c => IsLegal(c, picks))
            .ToList();
    }

    private static List<DraftCopy> Offerable(int slot)
    {
        var legal = Legal(slot, true);
        var picks = Picked.Values.ToList();
        var spreadOffer = SpreadOffers.GetValueOrDefault(slot);
        var factionChoices = spreadOffer == null
            ? []
            : legal.Where(copy => DraftPlan.IsFaction(copy.Alignment, spreadOffer.Faction)).ToList();

        if (spreadOffer != null)
        {
            if (factionChoices.Count == 0)
            {
                SpreadOffers.Remove(slot);
                return legal;
            }

            var otherForcedOffers = SpreadOffers
                .Where(pair => pair.Key != slot &&
                    pair.Value.Faction == spreadOffer.Faction && !Offers.ContainsKey(pair.Key) && IsOpen(pair.Key))
                .Count();
            var maxOptions = Math.Max(1, factionChoices.Count - otherForcedOffers);
            return Choose(factionChoices, Math.Min(Opts.OfferedRolesCount, maxOptions), DraftFairness.Weight(slot));
        }

        var candidates = legal.Where(copy =>
            !DraftPlan.IsFaction(copy.Alignment, DraftFaction.Impostor) &&
            !DraftPlan.IsFaction(copy.Alignment, DraftFaction.Neutral)).ToList();
        // A mixed seat can offer just one killer, even when every card fits in the hand.
        // Weight the odds of including that card too. At weight 1 the odds stay 1:1.
        var roll = Random.value;
        var killerWeight = DraftFairness.Weight(slot);
        var killerChance = killerWeight / (1f + killerWeight);
        if (roll < Mathf.Max(OptionalHostileOfferChance, killerChance))
        {
            var optionalFactionChoices = legal.Where(copy =>
            {
                var faction = DraftPlan.IsFaction(copy.Alignment, DraftFaction.Impostor)
                    ? DraftFaction.Impostor
                    : DraftFaction.Neutral;
                return DraftPlan.IsFaction(copy.Alignment, faction) &&
                       (_plan.RemainingSpreadNeed(picks, faction) == 0 || _plan.HasMixedSeat(faction));
            }).ToList();
            var nudge = Choose(optionalFactionChoices, 1, killerWeight).FirstOrDefault();
            if (nudge != null && roll < (DraftFairness.IsKiller(nudge.Alignment) ? killerChance : OptionalHostileOfferChance))
            {
                candidates.Add(nudge);
            }
        }

        if (candidates.Count > 0)
        {
            return candidates;
        }

        if (legal.Count == 0)
        {
            return legal;
        }

        var neededFaction = new[] { DraftFaction.Impostor, DraftFaction.Neutral }
            .Where(faction => _plan.RemainingSpreadNeed(picks, faction) > 0)
            .OrderByDescending(faction => _plan.RemainingSpreadNeed(picks, faction))
            .FirstOrDefault();
        var neededChoices = legal
            .Where(copy => DraftPlan.IsFaction(copy.Alignment, neededFaction))
            .ToList();
        return neededChoices.Count > 0 ? Choose(neededChoices, 1) : legal;
    }

    private static List<DraftCopy> Choose(List<DraftCopy> candidates, int count, float killerWeight = 1f)
    {
        var chosen = new List<DraftCopy>();
        while (chosen.Count < count)
        {
            var remaining = candidates.Where(c => chosen.All(x => x.RoleId != c.RoleId)).ToList();
            if (remaining.Count == 0) break;

            var weights = remaining
                .Select(c => c.Chance * Mathf.Pow(DiversityPenalty, chosen.Count(x => x.Alignment == c.Alignment))
                    * (DraftFairness.IsKiller(c.Alignment) ? killerWeight : 1f))
                .ToList();
            var roll = Random.value * weights.Sum();
            var index = 0;
            while (index < remaining.Count - 1 && (roll -= weights[index]) > 0f)
            {
                index++;
            }

            chosen.Add(remaining[index]);
        }

        return chosen;
    }

    private static void TopUp(List<DraftCopy> chosen, List<DraftCopy> source, int count)
    {
        if (chosen.Count >= count) return;

        var rest = source.Where(x => chosen.All(c => c.RoleId != x.RoleId)).ToList();
        chosen.AddRange(Choose(rest, count - chosen.Count));
    }

    private static List<DraftCopy> RandomCrewBucket(int slot, bool respectReserved)
    {
        return Legal(slot, respectReserved).Where(x => DraftRolePool.Crew.Contains(x.Alignment)).ToList();
    }

    private static void Offer(int slot, bool isShuffle = false)
    {
        var seen = Seen.TryGetValue(slot, out var known) ? known : Seen[slot] = [];
        var count = Math.Max(1, Opts.OfferedRolesCount);

        var preferred = Offerable(slot);
        var chosen = Choose(preferred.Where(x => !seen.Contains(x.RoleId)).ToList(), count, DraftFairness.Weight(slot));
        if (chosen.Count < count)
        {
            var fallback = RandomCrewBucket(slot, true);
            TopUp(chosen, fallback.Where(x => !seen.Contains(x.RoleId)).ToList(), count);
            TopUp(chosen, preferred, count);
            TopUp(chosen, fallback, count);
            TopUp(chosen, RandomCrewBucket(slot, false), count);
        }

        if (chosen.Count < count)
        {
            MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Warning,
                $"[DraftEngine] Only {chosen.Count}/{count} legal roles exist for slot {slot}");
        }

        if (isShuffle && chosen.Count(x => !seen.Contains(x.RoleId)) < count)
        {
            var state = DraftManager.GetStateForSlot(slot);
            if (state != null)
            {
                DraftNetworkHelper.NotifyShuffleLimited(state.PlayerId);
            }
        }

        seen.UnionWith(chosen.Select(x => x.RoleId));
        Offers[slot] = chosen.Select(x => x.RoleId).ToList();
        Announce(slot);
    }

    private static void Announce(int slot)
    {
        var state = DraftManager.GetStateForSlot(slot);
        state.IsPickerReady = false;
        AnnouncedAt[slot] = Time.time;
        DraftNetworkHelper.SendTurnAnnouncement(slot, state.PlayerId, Offers[slot], _turn, state.TimeLeft);
    }

    private static void Revalidate()
    {
        foreach (var slot in Offers.Keys.ToList())
        {
            var legal = Legal(slot, false).Select(x => x.RoleId).ToHashSet();
            if (IsOpen(slot) && Offers[slot].Any(id => !legal.Contains(id)))
            {
                // Not the player's fault, so they get a moment to read the new cards.
                var state = DraftManager.GetStateForSlot(slot);
                if (state != null && state.TimeLeft < MinReofferWindow)
                {
                    state.TimeLeft = MinReofferWindow;
                }

                Offer(slot);
            }
        }
    }

    private static void AutoPick(int slot)
    {
        var offer = Offers.GetValueOrDefault(slot) ?? [];
        var roleId = offer.Count > 0 ? offer[Random.RandomRangeInt(0, offer.Count)] : (ushort)0;
        var copy = _pool.FirstOrDefault(x => offer.Count > 0 && x.RoleId == roleId);
        Commit(slot, copy ?? Choose(Offerable(slot), 1).FirstOrDefault() ?? GetFallback(), true);
    }

    /// <summary>
    /// Used when the plan cannot be completed anymore, for example because roles excluded each other.
    /// Missing Impostors matter most.
    /// </summary>
    private static DraftCopy? GetFallback()
    {
        var picks = Picked.Values.ToList();
        foreach (var faction in new[] { DraftFaction.Impostor, DraftFaction.Neutral, DraftFaction.Crewmate })
        {
            if (faction != DraftFaction.Crewmate && _plan.RemainingSpreadNeed(picks, faction) == 0)
            {
                continue;
            }

            var copy = Choose(_pool.Where(x => DraftPlan.IsFaction(x.Alignment, faction)).ToList(), 1).FirstOrDefault();
            if (copy != null)
            {
                return copy;
            }
        }

        return null;
    }

    private static void Commit(int slot, DraftCopy? copy, bool timedOut)
    {
        var state = DraftManager.GetStateForSlot(slot);
        if (state == null || state.HasPicked) return;

        var fulfillsCrewSeat = SpreadOffers.TryGetValue(slot, out var spreadOffer) &&
            spreadOffer.Faction == DraftFaction.Crewmate;
        state.ChosenRoleId = copy?.RoleId ?? (ushort)RoleTypes.Crewmate;
        state.HasPicked = true;
        Offers.Remove(slot);
        SpreadOffers.Remove(slot);

        if (fulfillsCrewSeat)
        {
            _doubleDraftCrewSlotsRemaining = Math.Max(0, _doubleDraftCrewSlotsRemaining - 1);
        }

        if (copy != null)
        {
            Picked[slot] = copy;
            Take(copy);
            if (copy.Weight > 1)
            {
                var extraSeats = copy.Weight - 1;
                _plan.AddCrewSeats(extraSeats, _basePool);
                _doubleDraftCrewSlotsRemaining += extraSeats;
            }
        }

        MiscUtils.LogInfo(Events.TownOfUsEventHandlers.LogLevel.Info,
            $"[DraftEngine] Slot {slot} gets {DraftRolePool.GetRoleNameFromId(state.ChosenRoleId)}{(timedOut ? " (picked by the host)" : string.Empty)}");
        DraftNetworkHelper.BroadcastPickConfirmed(slot, state.ChosenRoleId, timedOut);
        Revalidate();
    }

    private static void Finish()
    {
        _running = false;
        var mode = Opts.DraftRecap;
        var entries = DraftManager.States.OrderBy(s => s.SlotNumber).Select(s => Recap(s, mode)).ToList();

        DraftApplier.StorePendingDraftStates(DraftManager.States);
        DraftNetworkHelper.BroadcastRecap(entries, mode);
        Coroutines.Start(StartGame());
    }

    private static RecapEntry Recap(DraftSlotState state, DraftRecapMode mode)
    {
        var name = DraftRolePool.GetRoleNameFromId(state.ChosenRoleId) ?? "Unknown";
        var role = DraftUiManager.ResolveRole(state.ChosenRoleId);
        if (!role)
        {
            return new RecapEntry(state.SlotNumber, name, name.ToUpperInvariant(), "FFFFFF");
        }

        var label = mode switch
        {
            DraftRecapMode.Role => name,
            DraftRecapMode.Alignment => MiscUtils.GetParsedRoleAlignment(role),
            _ => DraftUiManager.GetTeamLabel(role)
        };
        var color = mode == DraftRecapMode.Role ? role.TeamColor : MiscUtils.GetRoleFactionColor(role, true);
        return new RecapEntry(state.SlotNumber, name, label.ToUpperInvariant(), ColorUtility.ToHtmlStringRGB(color));
    }

    private static IEnumerator StartGame()
    {
        // The draft stays active until the recap has been shown.
        for (var waited = 0f; DraftManager.IsDraftActive && waited < MaxRecapWait; waited += Time.deltaTime)
        {
            yield return null;
        }

        if (IsHostInLobby() && DraftManager.IsDraftActive)
        {
            DraftManager.Reset(cancelledBeforeCompletion: false);
        }

        // The game does its own countdown. It stops whenever somebody joins or leaves, so it may have to be started again.
        // Cancelling it by hand discards the draft.
        while (IsHostInLobby() && GameStartManager.InstanceExists && DraftApplier.PendingDraftStates.Count > 0)
        {
            var manager = GameStartManager.Instance;
            if (DraftApplier.LostAllImpostors())
            {
                DraftApplier.Clear();
                manager.ResetStartState();
                DraftRpcs.RpcCreateNotif(PlayerControl.LocalPlayer, MiraLocaleManager.Get("TouDraftImpostorsLeftNotif",
                    "Every drafted Impostor has left. Start a new draft!"));
                yield break;
            }

            if (manager.startState is GameStartManager.StartingStates.NotStarting)
            {
                manager.ReallyBegin(false);
            }

            yield return null;
        }
    }
}
