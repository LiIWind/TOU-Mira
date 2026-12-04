using System.Reflection;
using MiraAPI.GameOptions;
using TownOfUs.Options;
using TownOfUs.Roles.Other;
using UnityEngine;

namespace TownOfUs.Modules.DraftMode;

public static class DraftManager
{
    private const float DisconnectConfirmSeconds = 1.5f;
    private static readonly List<DraftSlotState> SlotStates = [];
    private static readonly Dictionary<byte, float> DisconnectSuspectSince = [];
    private static int _currentTurn;

    public static bool IsDraftActive;

    /// <summary>
    /// Gets or sets a value indicating whether picking is over and the recap is shown.
    /// </summary>
    public static bool IsRecap { get; set; }

    /// <summary>
    /// Gets a number that changes with every draft, so a late callback of an earlier draft can tell it is stale.
    /// </summary>
    public static int Generation { get; private set; }

    public static int CurrentTurnNumber => _currentTurn;
    public static int CurrentTurnSlot { get; private set; } = -1;
    public static int TotalSlots { get; private set; }
    public static float TurnDuration { get; private set; } = 10f;
    public static IEnumerable<int> TurnOrder => SlotStates.Select(s => s.SlotNumber).OrderBy(x => x);
    public static IReadOnlyList<DraftSlotState> States => SlotStates;

    public static void Begin(Dictionary<byte, int> playerSlots)
    {
        DraftApplier.PendingDraftStates.Clear();
        SlotStates.Clear();
        DisconnectSuspectSince.Clear();
        foreach (var (playerId, slot) in playerSlots)
        {
            SlotStates.Add(new DraftSlotState { PlayerId = playerId, SlotNumber = slot });
        }

        Generation++;
        IsDraftActive = true;
        IsRecap = false;
        TotalSlots = playerSlots.Count;
        _currentTurn = 0;
        CurrentTurnSlot = -1;
        TurnDuration = OptionGroupSingleton<RoleOptions>.Instance.TurnDurationSeconds.Value;
        DraftTicker.EnsureExists();
        DraftSidebarManager.InvalidateCache();
    }

    public static void Remove(int slot)
    {
        SlotStates.RemoveAll(s => s.SlotNumber == slot);
        DraftSidebarManager.InvalidateCache();
        DraftStatusOverlay.Refresh();
    }

    public static void SetClientTurn(int turnNumber, int slot, float timeLeft)
    {
        if (turnNumber != _currentTurn)
        {
            _currentTurn = turnNumber;
            TurnDuration = OptionGroupSingleton<RoleOptions>.Instance.TurnDurationSeconds.Value;
            foreach (var s in SlotStates)
            {
                s.IsPickingNow = false;
                s.PendingPickIndex = 255;
                s.PendingPickRoleId = 0;
                s.PendingPickTurnNumber = -1;
            }
        }

        CurrentTurnSlot = slot;
        var target = GetStateForSlot(slot);
        if (target != null)
        {
            target.IsPickingNow = true;

            // The host's timer belongs to the draft engine. Taking it back from an announcement would restart the
            // grace period of an overdue turn on every re-announce.
            if (!AmongUsClient.Instance.AmHost)
            {
                target.TimeLeft = timeLeft;
            }

            target.PendingPickIndex = 255;
            target.PendingPickRoleId = 0;
            target.PendingPickTurnNumber = turnNumber;
        }

        DraftSidebarManager.InvalidateCache();
        DraftStatusOverlay.Refresh();
    }

    public static void ConfirmPick(int slot, ushort roleId)
    {
        var state = GetStateForSlot(slot);
        if (state == null) return;

        if (!AmongUsClient.Instance.AmHost && (roleId != 0 || !state.HasPicked))
        {
            state.ChosenRoleId = roleId;
        }

        state.HasPicked = true;
        state.IsPickingNow = false;
        state.PendingPickIndex = 255;
        state.PendingPickRoleId = 0;
        state.PendingPickTurnNumber = -1;

        if (PlayerControl.LocalPlayer != null && state.PlayerId == PlayerControl.LocalPlayer.PlayerId && roleId != 0)
            DraftStatusOverlay.NotifyLocalPlayerPicked(roleId);

        DraftSidebarManager.InvalidateCache();
        DraftStatusOverlay.Refresh();
    }

    public static void NotifyPickerReady(byte playerId)
    {
        var state = GetStateForPlayer(playerId);
        state?.IsPickerReady = true;
    }

    public static int GetSlotForPlayer(byte playerId) => GetStateForPlayer(playerId)?.SlotNumber ?? -1;

    public static DraftSlotState? GetStateForSlot(int slot) => SlotStates.FirstOrDefault(s => s.SlotNumber == slot);

    public static DraftSlotState? GetStateForPlayer(byte playerId) => SlotStates.FirstOrDefault(s => s.PlayerId == playerId);

    public static bool IsBot(byte playerId)
    {
        var data = MiscUtils.PlayerById(playerId)?.Data;
        if (data == null) return false;

        var type = data.GetType();
        var flag = type.GetProperty("IsBot", BindingFlags.Public | BindingFlags.Instance)
                   ?? type.GetProperty("IsDummy", BindingFlags.Public | BindingFlags.Instance);
        return flag?.GetValue(data) is true;
    }

    public static bool IsPlayerGone(byte playerId)
    {
        var player = MiscUtils.PlayerById(playerId);
        if (player == null || player.Data == null || player.Data.Disconnected) return true;

        var offline = AmongUsClient.Instance.NetworkMode is NetworkModes.LocalGame or NetworkModes.FreePlay;
        if (offline || AmongUsClient.Instance.GetClient(player.OwnerId) != null)
        {
            DisconnectSuspectSince.Remove(playerId);
            return false;
        }

        if (!DisconnectSuspectSince.TryGetValue(playerId, out var since))
        {
            DisconnectSuspectSince[playerId] = Time.time;
            return false;
        }

        return Time.time - since >= DisconnectConfirmSeconds;
    }

    public static bool IsPlayerDisconnected(byte playerId) => IsPlayerGone(playerId) || IsBot(playerId);

    public static void Reset(bool cancelledBeforeCompletion)
    {
        IsDraftActive = false;
        IsRecap = false;

        // After a finished draft the picks are still needed: they are applied once the game starts.
        if (cancelledBeforeCompletion)
        {
            DraftApplier.Clear();
        }

        SlotStates.Clear();
        DisconnectSuspectSince.Clear();
        _currentTurn = 0;
        CurrentTurnSlot = -1;
        TotalSlots = 0;

        DraftStatusOverlay.SetState(OverlayState.Hidden);
        DraftSidebarManager.InvalidateCache();

        // Only the host: this is sent to everyone, and a slower client would disturb the host's countdown.
        if (AmongUsClient.Instance.AmHost && GameStartManager.InstanceExists)
        {
            GameStartManager.Instance.ResetStartState();
        }
    }

    public static bool IsDraftablePlayer(PlayerControl? player)
    {
        if (player == null || player.Data == null || player.Data.Disconnected)
        {
            return false;
        }

        return !SpectatorRole.TrackedSpectators.Contains(player.GetBestPlayerDenomination());
    }

    public static bool IsDraftablePlayer(byte playerId)
    {
        var player = MiscUtils.PlayerById(playerId);
        return IsDraftablePlayer(player);
    }
}

public class RecapEntry(int slotNumber, string roleName, string teamLabel = null!, string colorHex = null!)
{
    public int SlotNumber { get; } = slotNumber;
    public string RoleName { get; } = roleName;
    public string TeamLabel { get; } = teamLabel ?? "Unknown";
    public string ColorHex { get; } = colorHex ?? "FFFFFF";
}

public class DraftSlotState
{
    public byte PlayerId;
    public int SlotNumber;
    public ushort ChosenRoleId;
    public bool HasPicked;
    public bool IsPickingNow;
    public bool IsPickerReady;
    public byte PendingPickIndex = 255;
    public ushort PendingPickRoleId;
    public int PendingPickTurnNumber = -1;

    private float _deadline;

    /// <summary>
    /// Gets or sets the time left to pick. Real time, so that a stuttering client does not fall behind the host.
    /// </summary>
    public float TimeLeft
    {
        get => Mathf.Max(0f, _deadline - Time.realtimeSinceStartup);
        set => _deadline = Time.realtimeSinceStartup + value;
    }

    public float TimeOverdue => Mathf.Max(0f, Time.realtimeSinceStartup - _deadline);
}