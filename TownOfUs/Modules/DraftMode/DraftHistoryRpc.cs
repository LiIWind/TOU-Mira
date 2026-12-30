using Hazel;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;

namespace TownOfUs.Modules.DraftMode;

internal sealed record DraftHistory(int GameId, Dictionary<int, (float Balance, bool LastKiller)> Players);

[RegisterCustomRpc((uint)TownOfUsRpc.DraftHistory)]
internal sealed class DraftHistoryRpc(TownOfUsPlugin plugin, uint id)
    : PlayerCustomRpc<TownOfUsPlugin, DraftHistory>(plugin, id)
{
    public override RpcLocalHandling LocalHandling => RpcLocalHandling.None;

    // Send only after roles have actually been assigned, or to a newly validated lobby member.
    // Connection IDs are sufficient for migration. Account IDs and names stay local.
    internal static void SendSnapshot(int? recipient = null)
    {
        var client = AmongUsClient.Instance;
        if (!client || !client.AmHost || !PlayerControl.LocalPlayer) return;
        var balances = DraftFairness.Snapshot();
        if (balances.Count == 0) return;
        var data = new DraftHistory(client.GameId, balances);
        if (recipient.HasValue)
            Rpc<DraftHistoryRpc>.Instance.SendTo(PlayerControl.LocalPlayer, recipient.Value, data);
        else
            Rpc<DraftHistoryRpc>.Instance.Send(PlayerControl.LocalPlayer, data);
    }

    public override void Write(MessageWriter writer, DraftHistory? data)
    {
        writer.Write(data?.GameId ?? 0);
        writer.Write((byte)(data?.Players.Count ?? 0));
        if (data == null) return;
        foreach (var (owner, credit) in data.Players)
        {
            writer.Write(owner);
            writer.Write(credit.Balance);
            writer.Write(credit.LastKiller);
        }
    }

    public override DraftHistory Read(MessageReader reader)
    {
        if (reader.BytesRemaining < sizeof(int) + sizeof(byte)) return new DraftHistory(0, []);
        var gameId = reader.ReadInt32();
        var count = reader.ReadByte();
        var data = new DraftHistory(gameId, []);
        if (reader.BytesRemaining < count * (sizeof(int) + sizeof(float) + sizeof(byte))) return data;
        for (var i = 0; i < count; i++)
        {
            var owner = reader.ReadInt32();
            var balance = reader.ReadSingle();
            var last = reader.ReadBoolean();
            if (!float.IsFinite(balance) || !data.Players.TryAdd(owner, (balance, last)))
                return new DraftHistory(gameId, []);
        }
        return data;
    }

    public override void Handle(PlayerControl innerNetObject, DraftHistory? data)
    {
        var client = AmongUsClient.Instance;
        if (!client || client.AmHost || !innerNetObject || innerNetObject.OwnerId != client.HostId ||
            data == null || data.GameId != client.GameId || data.Players.Count == 0) return;
        DraftFairness.Receive(data.GameId, data.Players);
    }
}
