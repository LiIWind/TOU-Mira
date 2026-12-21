using MiraAPI.GameOptions;
using MiraAPI.Hud;
using TownOfUs.Buttons.Impostor;
using TownOfUs.Modules.Components;
using TownOfUs.Networking;
using TownOfUs.Options;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;
using static TownOfUs.Modules.LilWindRoles.PortalRules;
using static TownOfUs.Modules.Portals.PortalGeometry;

namespace TownOfUs.Modules.Portals;

internal static class PortalRuntime
{
    private sealed class Pair(float ready)
    {
        internal Stage Stage;
        internal int Revision;
        internal int LastRequest;
        internal Vector2 A, B;
        internal float Ready = ready;
        internal Contact Contact;
        internal readonly PortalMarkers Markers = new();
    }

    private static readonly Dictionary<byte, Pair> Pairs = [];
    private static PortalmasterOptions Options => OptionGroupSingleton<PortalmasterOptions>.Instance;
    private static int round, sequence, pending;
    private static float firstReady, timeout, immuneUntil;
    private static bool active;
    private static bool Playing => active && ShipStatus.Instance && !MeetingHud.Instance && !ExileController.Instance;
    private static Pair Get(byte id)
    {
        if (!Pairs.TryGetValue(id, out var pair)) Pairs[id] = pair = new Pair(firstReady);
        return pair;
    }

    internal static Stage LocalStage => PlayerControl.LocalPlayer &&
        Pairs.TryGetValue(PlayerControl.LocalPlayer.PlayerId, out var pair) ? pair.Stage : Stage.Empty;

    private static bool IsOwner(PlayerControl? p) =>
        p != null && p && p.Data && !p.Data.Disconnected && !p.HasDied() && p.Data.Role is PortalmasterRole;

    internal static float FirstDelay => Mathf.Max(0, firstReady - Time.time);

    internal static void Teleported()
    {
        foreach (var pair in Pairs.Values) LilWindRoles.PortalRules.Teleported(ref pair.Contact);
    }

    internal static void StartRound(bool intro)
    {
        ClearAll();
        round = HudManagerHelper.Instance.CurrentRound;
        firstReady = Time.time + (intro
            ? OptionGroupSingleton<InitialRoundOptions>.Instance.ButtonStartDelay(Options.PlacementDelay, 5f)
            : 5f);
        active = true;
        if (IsOwner(PlayerControl.LocalPlayer)) CustomButtonSingleton<PortalPlaceButton>.Instance.RefreshPlacement();
    }

    internal static void ClearAll()
    {
        active = false;
        pending = sequence = round = 0;
        immuneUntil = 0;
        foreach (var pair in Pairs.Values) pair.Markers.Clear();
        Pairs.Clear();
    }

    internal static void ClearOwner(byte id, bool knownOwner = false)
    {
        if (!active) return;
        if (PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.PlayerId == id) pending = 0;
        if (!knownOwner && !Pairs.ContainsKey(id)) return;
        var pair = Get(id);
        if ((pair.Stage is Stage.Empty or Stage.Spent) && pair.Revision != 0) return;
        // Keep a tombstone until the next round, including across resurrection.
        Pairs[id] = new Pair(Time.time + 5)
        {
            Stage = pair.Stage == Stage.Linked ? Stage.Spent : Stage.Empty,
            Revision = ClearedRevision(pair.Revision),
            LastRequest = pair.LastRequest
        };
        pair.Markers.Clear();
    }

    internal static void Tick(PlayerControl player)
    {
        if (!active || Pairs.Count == 0) return;
        bool? eligible = null;
        foreach (var pair in Pairs.Values)
        {
            if (pair.Stage is Stage.Empty or Stage.Spent) continue;
            pair.Markers.Animate();
            if (pair.Stage != Stage.Linked) continue;

            eligible ??= Playing && CanTravel(player);
            var feet = player.GetTruePosition();
            var now = Time.time;
            pair.Contact.ImmuneUntil = immuneUntil;
            var entry = Sample(ref pair.Contact, At(feet), At(pair.A), At(pair.B), Options.Radius, now, eligible.Value);
            if (entry == End.None) continue;

            var source = entry == End.A ? pair.A : pair.B;
            var destination = entry == End.A ? pair.B : pair.A;
            if (!Visible(player, source) || !CanStandAt(player, destination)) continue;

            AfterWarp(ref pair.Contact, At(destination), now, Options.Immunity);
            immuneUntil = pair.Contact.ImmuneUntil;
            var offset = (Vector2)player.transform.position - feet;
            player.NetTransform.RpcSnapTo(destination + offset);
            TouAudio.PlaySound(LilWindAssets.PortalTravelSound);
            if (ModCompatibility.IsSubmerged())
            {
                ModCompatibility.ChangeFloor(destination.y > -7);
                ModCompatibility.CheckOutOfBoundsElevator(player);
            }
            return;
        }
    }

    private static bool ValidPlacement(PlayerControl p, Pair pair, Vector2 feet) =>
        CanMove(p) && CanStandAt(p, feet) && (pair.Stage == Stage.Empty ||
        (pair.Stage == Stage.OnlyA && CanPair(At(pair.A), At(feet), Options.Radius) && CanStandAt(p, pair.A)));

    internal static bool CanRequest()
    {
        var p = PlayerControl.LocalPlayer;
        if (!Playing || !IsOwner(p) || (pending != 0 && Time.time < timeout)) return false;
        var pair = Get(p.PlayerId);
        return Time.time >= pair.Ready && ValidPlacement(p, pair, p.GetTruePosition());
    }

    internal static bool BeginRequest()
    {
        if (!CanRequest()) return false;
        pending = ++sequence;
        timeout = Time.time + 3;
        return true;
    }

    internal static void SendRequest()
    {
        var p = PlayerControl.LocalPlayer;
        var pair = Get(p.PlayerId);
        var endpoint = (byte)(pair.Stage + 1);
        if (TutorialManager.InstanceExists) Request(p, round, pair.Revision, pending, endpoint, p.GetTruePosition());
        else PortalRpcs.RpcPortalRequestPlace(p, round, pair.Revision, pending, endpoint, p.GetTruePosition());
    }

    internal static void Request(PlayerControl owner, int requestedRound, int expected, int request, byte endpoint, Vector2 feet)
    {
        if (!Playing || requestedRound != round || !IsOwner(owner) || request <= 0 ||
            (!TutorialManager.InstanceExists && !AmongUsClient.Instance.AmHost)) return;

        var pair = Get(owner.PlayerId);
        var accepted = request > pair.LastRequest && CanPlace(pair.Stage, pair.Revision, expected, endpoint, Time.time, pair.Ready)
            && NearOwner(owner, feet) && ValidPlacement(owner, pair, feet);
        pair.LastRequest = Math.Max(pair.LastRequest, request);
        var stage = accepted ? (Stage)endpoint : pair.Stage;
        var revision = accepted ? pair.Revision + 1 : pair.Revision;
        var a = accepted && stage == Stage.OnlyA ? feet : pair.A;
        var b = accepted && stage == Stage.Linked ? feet : pair.B;
        if (TutorialManager.InstanceExists) Confirm(owner.PlayerId, round, revision, request, accepted, stage, a, b);
        else PortalRpcs.RpcPortalConfirmState(PlayerControl.LocalPlayer, owner.PlayerId, round, revision,
            request, accepted, (byte)stage, a, b);
    }

    internal static void Confirm(byte id, int messageRound, int revision, int request, bool accepted,
        Stage stage, Vector2 a, Vector2 b)
    {
        if (!Playing || messageRound != round || request <= 0 || !At(a).Valid || !At(b).Valid ||
            stage > Stage.Linked || (stage == Stage.Linked && !CanPair(At(a), At(b), Options.Radius))) return;
        var owner = MiscUtils.PlayerById(id);
        if (owner == null || !IsOwner(owner)) return;
        var pair = Get(id);
        if (pair.Stage == Stage.Spent || revision < pair.Revision) return;
        pair.LastRequest = Math.Max(pair.LastRequest, request);
        if (owner.AmOwner && (pending == request || revision > pair.Revision)) pending = 0;
        // A refusal can still carry a newer snapshot after a lost confirmation.
        if (!accepted && revision == pair.Revision) return;
        if (!IsNewer(round, messageRound, pair.Revision, revision, stage)) return;

        pair.Revision = revision;
        pair.Stage = stage;
        pair.A = a;
        pair.B = b;
        pair.Ready = Time.time + Options.PlacementDelay;
        if (stage == Stage.Linked && PlayerControl.LocalPlayer)
            Sample(ref pair.Contact, At(PlayerControl.LocalPlayer.GetTruePosition()), At(a), At(b), Options.Radius, Time.time, true);

        if (!owner.AmOwner) return;
        pair.Markers.Clear();
        pair.Markers.Add(owner, a, Options.Radius, true);
        if (accepted) TouAudio.PlaySound(stage == Stage.OnlyA
            ? LilWindAssets.PortalPlaceASound : LilWindAssets.PortalPlaceBSound);
        if (stage == Stage.Linked) pair.Markers.Add(owner, b, Options.Radius, false);
        CustomButtonSingleton<PortalPlaceButton>.Instance.RefreshPlacement();
    }
}
