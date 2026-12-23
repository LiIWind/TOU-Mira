using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities;
using TownOfUs.Buttons.Neutral;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Modifiers.Neutral;
using TownOfUs.Modifiers.Other;
using TownOfUs.Modules.Components;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Networking;
using TownOfUs.Options;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Crewmate;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Modules;

internal static class LooperSession
{
    private sealed class Entry(LooperState state)
    {
        public readonly LooperState State = state;
        public int LastRequest;
        public int Applied = -1;
    }

    private static readonly Dictionary<byte, Entry> Players = new();
    private static LooperOptions Options => OptionGroupSingleton<LooperOptions>.Instance;
    private static PlayerControl Local => PlayerControl.LocalPlayer;
    private static int hostId, sequence, pending;
    private static float retryAt, initialReady;
    private static bool running;
    private static LooperTimers? captured;
    private static (int Id, LooperTimers Timers)? saved;
    private static (int Round, int Id, Vector2 Point, int Frame)? move;
    internal static bool Busy => pending != 0 || move.HasValue;
    internal static int Round => HudManagerHelper.Instance.CurrentRound;
    internal static bool Current(int round) => running && !LobbyBehaviour.Instance && Round == round;
    private static bool InPlay => running && !LobbyBehaviour.Instance && !MeetingHud.Instance &&
        !ExileController.Instance && !TimeLordRewindSystem.IsRewinding;
    internal static bool Alive(PlayerControl p) => p && p.Data && p.Data.Role is LooperRole &&
        !p.Data.Disconnected && !p.HasDied();
    internal static bool CanAct(PlayerControl p) => InPlay && Alive(p) && AlchemistRole.CanWarp(p) &&
        !p.GetModifierComponent().HasModifier<PelicanSwallowedModifier>(checkInactive: true) &&
        !p.isKilling && !p.HasModifier<RoleblockedModifier>() &&
        !p.HasModifier<DisabledModifier>(x => !x.CanUseAbilities);

    private static Entry Get(byte id)
    {
        if (!Players.TryGetValue(id, out var e))
            Players[id] = e = new(new(Round, (int)Options.MaxSaves, initialReady));
        return e;
    }

    internal static LooperState State(PlayerControl p) => Get(p.PlayerId).State;

    private static void ResetLocal()
    {
        pending = 0;
        saved = null;
        captured = null;
        move = null;
    }

    internal static void Clear()
    {
        running = false;
        Players.Clear();
        LooperRpcs.Reset();
        ResetLocal();
    }

    internal static void StartRound(bool intro)
    {
        if (intro) Clear();
        ResetLocal();
        running = true;
        hostId = AmongUsClient.Instance.HostId;
        initialReady = Time.time + (intro
            ? OptionGroupSingleton<InitialRoundOptions>.Instance.ButtonStartDelay(Options.SaveCooldown, 10f)
            : 10f);
        // Track the same role holders even if nobody has pressed Save this round.
        foreach (var player in PlayerControl.AllPlayerControls.ToArray())
            if (Alive(player)) Get(player.PlayerId);
        foreach (var e in Players.Values) e.State.BeginRound(Round, initialReady);
    }

    internal static void Request()
    {
        if (Busy || !CanAct(Local) || !Local.CanMove) return;
        var state = State(Local);
        if (!state.Active.HasValue && (state.CooldownPaused || state.Remaining(Time.time) > 0)) return;
        pending = ++sequence;
        if (!state.Active.HasValue)
            captured = LooperTimers.Capture(CustomButtonSingleton<LooperKillButton>.Instance.Timer, Local.killTimer);
        Send(state, state.Active.HasValue ? LoopAction.Return : LoopAction.Save);
    }

    private static void Send(LooperState state, LoopAction action)
    {
        retryAt = Time.time + 2;
        LooperRpcs.RpcLooperRequest(Local, Round, state.Revision, pending, state.Active?.SaveId ?? 0, (byte)action);
    }

    // Only the owner sees their panel. Predict its transitions locally without blocking attacks
    // while the host confirms the deadline. The host never accepts a client-supplied duration.
    private static void UpdateCooldownPause()
    {
        if (pending != 0 || !Alive(Local)) return;
        var entry = Get(Local.PlayerId);
        var state = entry.State;
        var pause = InPlay && OptionGroupSingleton<VanillaTweakOptions>.Instance.CanPauseCooldown;
        if (!state.SetCooldownPaused(Time.time, pause)) return;
        var request = ++sequence;
        if (!Local.IsHost()) entry.LastRequest = request;
        var action = pause ? LoopAction.PauseCooldown : LoopAction.ResumeCooldown;
        LooperRpcs.RpcLooperRequest(Local, Round, state.Revision, request, 0, (byte)action);
    }

    internal static void Handle(PlayerControl actor, int round, int revision, int request, int save, LoopAction action)
    {
        if (!Current(round) || !Alive(actor) || request <= 0 || hostId != AmongUsClient.Instance.HostId) return;
        var id = actor.PlayerId;
        var entry = Get(id);
        var state = entry.State;
        Expire(id, state);
        var fresh = request > entry.LastRequest;
        entry.LastRequest = Math.Max(request, entry.LastRequest);
        if (action is LoopAction.PauseCooldown or LoopAction.ResumeCooldown)
        {
            if (fresh && revision == state.Revision)
                state.SetCooldownPaused(Time.time, action == LoopAction.PauseCooldown && InPlay &&
                    !OptionGroupSingleton<VanillaTweakOptions>.Instance.TickCooldownsInMinigame);
            Sync(id, state, request);
            return;
        }
        if (fresh && CanAct(actor) && revision == state.Revision)
        {
            var pos = actor.transform.position;
            if (action == LoopAction.Save && save == 0 &&
                state.TrySave(round, revision, Time.time, Options.WindowSeconds, pos.x, pos.y))
            {
                Publish(id, state, LoopReason.Saved, state.Active, request);
                return;
            }
            if (action == LoopAction.Return && state.TryReturn(save, Time.time, Options.SaveCooldown) is { } snapshot)
            {
                Publish(id, state, LoopReason.Manual, snapshot, request);
                return;
            }
        }
        Sync(id, state, request);
    }

    private static void Sync(byte id, LooperState state, int request)
    {
        var reason = state switch
        {
            { Active: not null } => LoopReason.SyncActive,
            { CooldownPaused: true } => LoopReason.SyncPaused,
            _ => LoopReason.SyncIdle
        };
        Publish(id, state, reason, state.Active, request);
    }

    private static void Publish(byte id, LooperState state, LoopReason reason, LooperSnapshot? snapshot,
        int request = 0, byte attacker = byte.MaxValue, bool reset = false)
    {
        var point = snapshot.GetValueOrDefault();
        LooperRpcs.RpcLooperStateChanged(Local, id, state.Round, state.Revision, point.SaveId, request,
            (byte)reason, state.Uses, state.Remaining(Time.time), new Vector2(point.X, point.Y), attacker, reset);
    }

    private static void Expire(byte id, LooperState state)
    {
        if (state.ExpireIfDue(Time.time, Options.SaveCooldown) is { } expired)
            Publish(id, state, LoopReason.Expired, expired);
    }

    internal static bool TryInterceptLethal(PlayerControl source, PlayerControl target, bool reset)
    {
        if (!Alive(target) || !InPlay || !Local.IsHost() || hostId != AmongUsClient.Instance.HostId ||
            PelicanRole.IsSwallowed(target)) return false;
        var state = State(target);
        Expire(target.PlayerId, state);
        if (state.Active is not { } active ||
            state.TryReturn(active.SaveId, Time.time, Options.SaveCooldown) is not { } snapshot) return false;
        Publish(target.PlayerId, state, LoopReason.Lethal, snapshot, 0, source.PlayerId, reset);
        return true;
    }

    internal static void Receive(byte id, int revision, int save, int request, LoopReason reason, int uses,
        float remaining, Vector2 point, byte attacker, bool reset)
    {
        if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(remaining) ||
            remaining < 0 || uses < 0 || uses > 5) return;
        var entry = Get(id);
        var state = entry.State;
        if (revision < state.Revision) return;
        // Panel transitions only change the deadline. A delayed pause must not undo a later resume.
        float? pausedSince = reason == LoopReason.SyncPaused ? Time.time : null;
        if (revision == state.Revision && request != 0 && request >= entry.LastRequest &&
            (reason is LoopReason.SyncIdle or LoopReason.SyncPaused ||
             (reason == LoopReason.SyncActive && pending == request && Local.PlayerId == id)))
            state.AdjustDeadline(Time.time + remaining, pausedSince);
        var active = reason is LoopReason.Saved or LoopReason.SyncActive;
        if (revision > state.Revision && !state.ApplyRemote(Round, revision, uses,
            active ? new LooperSnapshot(point.x, point.y, save) : null, Time.time + remaining, pausedSince)) return;
        entry.LastRequest = Math.Max(entry.LastRequest, request);

        var owner = Local.PlayerId == id;
        if (owner && pending != 0 && pending == request)
        {
            if (active && captured.HasValue) saved = (save, captured.Value);
            pending = 0;
            captured = null;
        }
        // The host has already mutated its state before local RPC delivery.
        if (revision <= entry.Applied) return;
        entry.Applied = revision;
        if (owner && reason == LoopReason.Saved) TouAudio.PlaySound(LilWindAssets.LooperSaveSound);
        if (reason == LoopReason.Lethal && reset && !owner && Local.PlayerId == attacker &&
            Local.Data.Role.CanUseKillButton) Local.SetKillTimer(Local.GetKillCooldown());
        if (!owner || active || !Alive(Local)) return;
        if ((reason is LoopReason.Manual or LoopReason.Lethal) && InPlay && !PelicanRole.IsSwallowed(Local))
        {
            move = (Round, save, point, Time.frameCount);
            TouAudio.PlaySound(LilWindAssets.LooperReturnSound);
            Notify(reason == LoopReason.Manual ? "Returned" : "SavedFromDeath");
        }
        else if (!move.HasValue)
        {
            saved = null;
            if (reason == LoopReason.Expired && InPlay) Notify("Expired");
        }
    }

    private static void Notify(string key)
    {
        var notification = Helpers.CreateAndShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.Looper" + key),
            Color.white, new Vector3(0, 1, -20), spr: LilWindAssets.LooperIcon);
        notification.AdjustNotification();
    }

    internal static void Cancel(PlayerControl? player)
    {
        if (!running || !player || !Players.TryGetValue(player!.PlayerId, out var entry)) return;
        if (player.AmOwner) ResetLocal();
        entry.State.SetCooldownPaused(Time.time, false);
        if (Local && Local.IsHost() && entry.State.Cancel(Time.time, Options.SaveCooldown) is { } snapshot)
            Publish(player.PlayerId, entry.State, LoopReason.Cancelled, snapshot);
    }

    internal static void CancelAll()
    {
        ResetLocal();
        if (!running || !Local) return;
        var host = Local.IsHost();
        foreach (var (id, entry) in Players)
        {
            entry.State.SetCooldownPaused(Time.time, false);
            if (host && entry.State.Cancel(Time.time, Options.SaveCooldown) is { } snapshot)
                Publish(id, entry.State, LoopReason.Cancelled, snapshot);
        }
    }

    internal static void Tick()
    {
        if (!running || !Local || !AmongUsClient.Instance || LobbyBehaviour.Instance) return;
        if (hostId != AmongUsClient.Instance.HostId)
        {
            hostId = AmongUsClient.Instance.HostId;
            ResetLocal();
            LooperRpcs.Reset();
            if (Local.IsHost())
            {
                foreach (var (id, entry) in Players)
                {
                    var state = entry.State;
                    var remaining = state.Active.HasValue ? Options.SaveCooldown : state.Remaining(Time.time);
                    state.BeginRound(Round, Time.time + remaining);
                    Sync(id, state, 0);
                }
            }
        }
        if (Local.IsHost())
            foreach (var (id, entry) in Players)
                if (entry.State.Active.HasValue) Expire(id, entry.State);

        UpdateCooldownPause();
        if (pending != 0 && Time.time >= retryAt && Alive(Local)) Send(State(Local), LoopAction.Sync);
        if (move is not { } m) return;
        if (!InPlay || !Alive(Local) || m.Round != Round || PelicanRole.IsSwallowed(Local))
        {
            ResetLocal();
            return;
        }
        if (Local.isKilling || Local.onLadder || Local.inMovingPlat)
        {
            move = (m.Round, m.Id, m.Point, Time.frameCount);
            return;
        }
        if (Time.frameCount <= m.Frame) return;
        move = null;
        if (MapBehaviour.Instance) MapBehaviour.Instance.Close();
        if (Minigame.Instance) Minigame.Instance.Close();
        Local.NetTransform.Halt();
        if (SafePoint(Local, m.Point) is { } destination)
        {
            Local.NetTransform.RpcSnapTo(destination);
            if (ModCompatibility.IsSubmerged()) ModCompatibility.ChangeFloor(Local.GetTruePosition().y > -7);
        }
        if (saved is { } pair && pair.Id == m.Id)
        {
            CustomButtonSingleton<LooperKillButton>.Instance.SetTimer(pair.Timers.KillButtonSeconds);
            Local.SetKillTimer(pair.Timers.PlayerKillSeconds);
        }
        else Warning($"Looper: missing timers for save {m.Id}");
        saved = null;
    }

    private static Vector2? SafePoint(PlayerControl player, Vector2 point)
    {
        var offset = (Vector2)(player.Collider.bounds.center - player.transform.position);
        var center = point + offset;
        var radius = NoclipGeometry.PlayerRadius(player) * 0.9f;
        var layers = NoclipGeometry.BlockingMask();
        bool Fits(Vector2 c) => NoclipGeometry.Fits(c, radius, layers);
        if (Fits(center)) return point;

        // Only move away from the face of a newly closed door nearest to the saved collider.
        var normal = Vector2.zero;
        foreach (var hit in Physics2D.OverlapCircleAll(center, radius, layers))
        {
            if (hit.isTrigger) continue;
            var bounds = hit.bounds;
            var delta = center - (Vector2)bounds.center;
            normal = bounds.size.x < bounds.size.y ? Vector2.right * Mathf.Sign(delta.x)
                : Vector2.up * Mathf.Sign(delta.y);
            break;
        }
        bool Safe(Vector2 c) => Vector2.Dot(c - center, normal) >= 0 && Fits(c);
        if (MiscUtils.GetCurrentMap == ExpandedMapNames.Polus && NoclipGeometry.PolusMask is { } mask)
        {
            var nearest = mask.FindNearestFeet(point.x, point.y, offset.x, offset.y, 0.75f,
                (x, y) => Safe(new Vector2(x, y)));
            return nearest.HasValue ? new Vector2(nearest.Value.X, nearest.Value.Y) : null;
        }
        for (var step = 1; step <= 30; step++)
        for (var i = 0; i < 32; i++)
        {
            var angle = i * Mathf.PI / 16;
            var delta = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (step * 0.025f);
            if (Safe(center + delta)) return point + delta;
        }
        return null;
    }
}
