using System.Collections;
using InnerNet;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules;

public readonly record struct CartographerEntry(byte PlayerId, string PlayerName);

public sealed class CartographerMarker : IDisposable
{
    private readonly byte _ownerId;
    private readonly HashSet<byte> _playersInside = [];
    private readonly Transform _transform;

    public CartographerMarker(PlayerControl owner, Vector3 position)
    {
        _ownerId = owner.PlayerId;
        _transform = CreateMarker(position);
        Coroutines.Start(FrameTimer());
    }

    // Names are captured when the player crosses the marker, so a later disconnect cannot break the report.
    public List<CartographerEntry> Entries { get; } = [];

    private static float Radius => OptionGroupSingleton<CartographerOptions>.Instance.MarkerRadius;

    public void Dispose()
    {
        if (_transform && _transform.gameObject)
        {
            Object.Destroy(_transform.gameObject);
        }
    }

    public IEnumerator FrameTimer()
    {
        while (true)
        {
            yield return null;

            // Checked after the yield: the marker may have been destroyed during the previous frame.
            if (!_transform)
            {
                yield break;
            }

            Update();
        }
    }

    private void Update()
    {
        if (!ShipStatus.Instance ||
            (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started && !TutorialManager.InstanceExists))
        {
            return;
        }

        var radius = Radius;
        foreach (var player in Helpers.GetAlivePlayers())
        {
            if (player.PlayerId == _ownerId || !player.Data)
            {
                continue;
            }

            if (Vector2.Distance(_transform.position, player.GetTruePosition()) > radius)
            {
                _playersInside.Remove(player.PlayerId);
                continue;
            }

            if (!_playersInside.Add(player.PlayerId))
            {
                continue;
            }

            Entries.RemoveAll(entry => entry.PlayerId == player.PlayerId);
            Entries.Add(new CartographerEntry(player.PlayerId, player.Data.PlayerName));

            var maxEntries = (int)OptionGroupSingleton<CartographerOptions>.Instance.EntriesPerMarker;
            while (Entries.Count > maxEntries)
            {
                Entries.RemoveAt(0);
            }
        }
    }

    private static Transform CreateMarker(Vector3 position)
    {
        // Sphere viewed head-on reads as a circle in the 2D game; its diameter matches the detection radius.
        var size = Radius * 2f;
        var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "CartographerMarker";
        marker.transform.position = position + new Vector3(0f, 0f, 0.001f);
        marker.transform.localScale = new Vector3(size, size, size);
        Object.Destroy(marker.GetComponent<SphereCollider>());

        var renderer = marker.GetComponent<MeshRenderer>();
        renderer.material = AuAvengersAnims.TrapMaterial;
        var color = TownOfUsColors.Cartographer;
        renderer.material.color = new Color(color.r, color.g, color.b, 0.35f);

        return marker.transform;
    }
}
