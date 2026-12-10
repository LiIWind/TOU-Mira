using MiraAPI.Modifiers;
using TownOfUs.Modules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modifiers.Impostor;

/// <summary>
/// Finding where a Noclip (or their body) can be put down when the walls come back. On Polus a painted mask of the
/// places to stand decides; elsewhere the floor is worked out from the ship's walls.
/// </summary>
public static class NoclipGeometry
{
    private const float ExitSearchRadius = 12f;

    // Far enough to reach the floor from anywhere on Polus.
    private const float MaskSearchDistance = 60f;

    // A little smaller than the player, so someone standing right against a wall still counts as fitting there.
    private const float MaskFitScale = 0.9f;

    private const string PolusMaskResource = "TownOfUs.Resources.LilWind.NoclipPolusMask.bin";

    private static readonly Lazy<NoclipMask?> PolusMaskLoader = new(LoadPolusMask);

    /// <summary>The painted places to stand on Polus; null when the mod has no mask.</summary>
    public static NoclipMask? PolusMask => PolusMaskLoader.Value;

    /// <summary>
    /// Where to put down a Noclip whose feet are at <paramref name="feet"/>: the feet themselves when that is a place
    /// to stand, otherwise the nearest one; null when there is none. On Polus the place is checked where the collider
    /// is, <paramref name="toCentre"/> away from the feet (it sits above them; zero for a body).
    /// </summary>
    public static Vector2? ChooseExit(Vector2 feet, Vector2 toCentre, Vector2 startFloor, PlayerControl self)
    {
        var mask = MiscUtils.GetCurrentMap == ExpandedMapNames.Polus ? PolusMask : null;
        if (mask == null)
        {
            return FindExit(feet, startFloor, self);
        }

        var radius = PlayerRadius(self) * MaskFitScale;
        var layers = BlockingMask();
        var exit = mask.FindNearestFeet(feet.x, feet.y, toCentre.x, toCentre.y, MaskSearchDistance,
            (x, y) => Fits(new Vector2(x, y), radius, layers));
        return exit.HasValue ? new Vector2(exit.Value.X, exit.Value.Y) : null;
    }

    public static float PlayerRadius(PlayerControl player)
    {
        var circle = player.Collider ? player.Collider.TryCast<CircleCollider2D>() : null;
        var radius = circle ? circle!.radius * Mathf.Abs(player.transform.lossyScale.x) : 0.2f;
        return Mathf.Clamp(radius, 0.15f, 0.3f);
    }

    /// <summary>
    /// Every layer a walking player bumps into. Taken from the "Players" layer and not from the player's own, as a
    /// dead player is moved to the ghost layer, which goes through everything.
    /// </summary>
    public static int BlockingMask()
    {
        var players = LayerMask.NameToLayer("Players");
        return players < 0
            ? Constants.ShipAndAllObjectsMask
            : Physics2D.GetLayerCollisionMask(players) & ~(1 << players);
    }

    /// <summary>Whether a player of this radius standing at the point touches nothing solid on these layers.</summary>
    public static bool Fits(Vector2 point, float radius, int layerMask)
    {
        // Room areas are triggers on the same layer as the walls, so only solid colliders count.
        foreach (var hit in Physics2D.OverlapCircleAll(point, radius, layerMask))
        {
            if (hit && !hit.isTrigger)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The floor around <paramref name="origin"/>: cells a little closer together than the player is wide, so no wall
    /// fits between two neighbouring cells the player fits in, filled outwards from places players are known to stand
    /// (a vent, another player, <paramref name="startFloor"/>). A wall's inside or the space off the map is never
    /// reached. Only the ship's walls count. Cell (x, y) is at origin + (x, y) * Step.
    /// </summary>
    public static (HashSet<(int X, int Y)> Floor, float Step) FloodFloor(Vector2 origin, float searchRadius,
        Vector2 startFloor, PlayerControl self)
    {
        var radius = PlayerRadius(self);
        var step = radius * 1.8f;
        var reach = Mathf.CeilToInt(searchRadius / step);

        var seeds = Object.FindObjectsOfType<Vent>().Select(x => (Vector2)x.transform.position)
            .Concat(PlayerControl.AllPlayerControls.ToArray()
                .Where(x => x && x != self && x.Data && !x.Data.IsDead && !x.inVent &&
                            !x.HasModifier<NoclipModifier>())
                .Select(x => x.GetTruePosition()))
            .Append(startFloor);

        var fits = new Dictionary<(int X, int Y), bool>();
        var floor = new HashSet<(int X, int Y)>();
        var queue = new Queue<(int X, int Y)>();

        foreach (var seed in seeds)
        {
            if ((seed - origin).magnitude > searchRadius + step)
            {
                continue;
            }

            var x0 = Mathf.RoundToInt((seed.x - origin.x) / step);
            var y0 = Mathf.RoundToInt((seed.y - origin.y) / step);
            for (var dx = -1; dx <= 1; dx++)
            {
                for (var dy = -1; dy <= 1; dy++)
                {
                    var cell = (x0 + dx, y0 + dy);
                    if (InArea(cell) && !floor.Contains(cell) && CellFits(cell) &&
                        !PhysicsHelpers.AnythingBetween(seed, ToPoint(cell), Constants.ShipOnlyMask, false))
                    {
                        floor.Add(cell);
                        queue.Enqueue(cell);
                    }
                }
            }
        }

        while (queue.TryDequeue(out var cell))
        {
            (int X, int Y)[] neighbours =
                [(cell.X + 1, cell.Y), (cell.X - 1, cell.Y), (cell.X, cell.Y + 1), (cell.X, cell.Y - 1)];
            foreach (var next in neighbours)
            {
                if (InArea(next) && !floor.Contains(next) && CellFits(next))
                {
                    floor.Add(next);
                    queue.Enqueue(next);
                }
            }
        }

        return (floor, step);

        bool InArea((int X, int Y) cell) => (cell.X * cell.X) + (cell.Y * cell.Y) <= reach * reach;

        Vector2 ToPoint((int X, int Y) cell) => origin + new Vector2(cell.X * step, cell.Y * step);

        bool CellFits((int X, int Y) cell)
        {
            if (!fits.TryGetValue(cell, out var known))
            {
                known = Fits(ToPoint(cell), radius, Constants.ShipOnlyMask);
                fits[cell] = known;
            }

            return known;
        }
    }

    /// <summary>
    /// The nearest floor cell to <paramref name="origin"/> (see <see cref="FloodFloor"/>); the origin itself when it is
    /// on the floor; null when there is no floor close by.
    /// </summary>
    public static Vector2? FindExit(Vector2 origin, Vector2 startFloor, PlayerControl self)
    {
        var (floor, step) = FloodFloor(origin, ExitSearchRadius, startFloor, self);
        if (floor.Contains((0, 0)))
        {
            return origin;
        }

        if (floor.Count == 0)
        {
            return null;
        }

        var nearest = floor.OrderBy(c => (c.X * c.X) + (c.Y * c.Y)).First();
        return origin + new Vector2(nearest.X * step, nearest.Y * step);
    }

    private static NoclipMask? LoadPolusMask()
    {
        using var stream = TownOfUsPlugin.TouAssembly.GetManifestResourceStream(PolusMaskResource);
        if (stream == null)
        {
            return null;
        }

        try
        {
            return NoclipMask.Read(stream);
        }
        catch (InvalidDataException e)
        {
            Error($"The Noclip mask of Polus could not be read: {e.Message}");
            return null;
        }
    }
}
