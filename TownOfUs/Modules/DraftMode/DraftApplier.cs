using AmongUs.GameOptions;

namespace TownOfUs.Modules.DraftMode;

public static class DraftApplier
{
    internal static List<DraftSlotState> PendingDraftStates = [];

    public static void Clear()
    {
        PendingDraftStates.Clear();
    }

    public static void StorePendingDraftStates(IReadOnlyList<DraftSlotState> slotStates)
    {
        PendingDraftStates = [.. slotStates.Where(state => state != null && MiscUtils.PlayerById(state.PlayerId) != null)];
    }

    /// <summary>
    /// Whether every drafted Impostor has left since the draft ended. The game would be over as soon as it starts.
    /// </summary>
    public static bool LostAllImpostors()
    {
        var impostors = PendingDraftStates.Where(x => DraftRolePool.IsImpostorRoleId(x.ChosenRoleId)).ToList();
        return impostors.Count > 0 && impostors.All(x => DraftManager.IsPlayerGone(x.PlayerId));
    }

    public static void ApplyDraftResults(IReadOnlyList<DraftSlotState> slotStates)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        var applied = new List<DraftSlotState>();
        foreach (var state in slotStates)
        {
            var player = MiscUtils.PlayerById(state.PlayerId);
            if (player == null || !DraftManager.IsDraftablePlayer(player)) continue;

            player.RpcSetRole((RoleTypes)state.ChosenRoleId);
            applied.Add(state);
        }

        // A completed draft can still be cancelled during the countdown.
        DraftFairness.Record(applied);
        if (applied.Count > 0) DraftHistoryRpc.SendSnapshot();
    }
}
