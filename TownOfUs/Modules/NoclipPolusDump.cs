using System.Globalization;
using System.Text;
using BepInEx;
using Il2CppInterop.Runtime;
using MiraAPI.Utilities;
using TownOfUs.Modifiers.Impostor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules;

/// <summary>
/// F8 in freeplay on Polus saves every obstacle of the map to LilWind/polus-colliders.json in the game folder. The
/// scripts that make the Noclip's mask of Polus turn it into an image to paint the places where players can stand.
/// Also saved: where the old wall check (only the ship's walls) thinks the floor is, to show where it leaks.
/// </summary>
public static class NoclipPolusDump
{
    public static void Save()
    {
        var local = PlayerControl.LocalPlayer;
        if (MiscUtils.GetCurrentMap != ExpandedMapNames.Polus || !ShipStatus.Instance || !local)
        {
            Notify("TownOfUsMira.LilWind.NoclipDumpNotPolus", "The obstacle dump only works on Polus");
            return;
        }

        var playersLayer = LayerMask.NameToLayer("Players");
        var blockingMask = NoclipGeometry.BlockingMask();
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);

        var colliders = new List<string>();
        foreach (var collider in Object.FindObjectsOfType<Collider2D>())
        {
            if (!collider || !collider.enabled || !collider.gameObject.activeInHierarchy ||
                collider.gameObject.layer == playersLayer)
            {
                continue;
            }

            var layer = collider.gameObject.layer;
            var blocks = !collider.isTrigger && (blockingMask & (1 << layer)) != 0;
            var entry = new StringBuilder();
            entry.Append(CultureInfo.InvariantCulture,
                $"{{\"name\": \"{Escape(collider.name)}\", \"type\": \"{collider.GetIl2CppType().Name}\", ");
            entry.Append(CultureInfo.InvariantCulture,
                $"\"layer\": {layer}, \"trigger\": {Bool(collider.isTrigger)}, \"blocks\": {Bool(blocks)}, ");

            List<Vector2> points;
            var paths = ShapePaths(collider, out var closed);
            var circle = collider.TryCast<CircleCollider2D>();
            if (paths != null)
            {
                entry.Append(CultureInfo.InvariantCulture, $"\"closed\": {Bool(closed)}, \"paths\": [");
                entry.AppendJoin(", ", paths.Select(path => "[" + string.Join(", ", path.Select(Point)) + "]"));
                entry.Append(']');
                points = paths.SelectMany(x => x).ToList();
            }
            else if (circle)
            {
                var centre = (Vector2)collider.transform.TransformPoint(collider.offset);
                var scale = collider.transform.lossyScale;
                var radius = circle!.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
                entry.Append(CultureInfo.InvariantCulture, $"\"center\": {Point(centre)}, \"radius\": {Number(radius)}");
                points = [centre - new Vector2(radius, radius), centre + new Vector2(radius, radius)];
            }
            else
            {
                var bounds = collider.bounds;
                entry.Append(CultureInfo.InvariantCulture,
                    $"\"bounds\": [{Number(bounds.min.x)}, {Number(bounds.min.y)}, {Number(bounds.max.x)}, {Number(bounds.max.y)}]");
                points = [bounds.min, bounds.max];
            }

            entry.Append('}');
            colliders.Add(entry.ToString());

            if (blocks)
            {
                foreach (var point in points)
                {
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
        }

        var floorPoints = new List<Vector2>();
        var floorStep = 0f;
        if (min.x <= max.x)
        {
            var centre = (min + max) / 2f;
            var (floor, step) = NoclipGeometry.FloodFloor(centre, ((max - min).magnitude / 2f) + 1f,
                local.GetTruePosition(), local);
            floorStep = step;
            floorPoints.AddRange(floor.Select(c => centre + new Vector2(c.X * step, c.Y * step)));
        }

        var json = new StringBuilder();
        json.Append("{\n  \"map\": \"Polus\",\n");
        json.Append(CultureInfo.InvariantCulture,
            $"  \"playerRadius\": {Number(NoclipGeometry.PlayerRadius(local))},\n");
        json.Append(CultureInfo.InvariantCulture, $"  \"playersLayer\": {playersLayer},\n");
        json.Append(CultureInfo.InvariantCulture, $"  \"blockingMask\": {blockingMask},\n");
        json.Append("  \"vents\": [");
        json.AppendJoin(", ", Object.FindObjectsOfType<Vent>().Select(x => Point(x.transform.position)));
        json.Append("],\n  \"colliders\": [\n    ");
        json.AppendJoin(",\n    ", colliders);
        json.Append(CultureInfo.InvariantCulture, $"\n  ],\n  \"autoFloor\": {{\"step\": {Number(floorStep)}, \"points\": [");
        json.AppendJoin(", ", floorPoints.Select(Point));
        json.Append("]}\n}\n");

        var path = Path.Combine(Paths.GameRootPath, "LilWind", "polus-colliders.json");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Error($"Could not save the Polus obstacle dump to {path}: {e.Message}");
            return;
        }

        Info($"Saved {colliders.Count} colliders and {floorPoints.Count} floor cells of Polus to {path}");
        Notify("TownOfUsMira.LilWind.NoclipDumpSaved", "Saved the Polus obstacle dump to the game folder (LilWind)");
    }

    /// <summary>Edges, polygons and boxes as lists of world points; null for any other shape.</summary>
    private static List<List<Vector2>>? ShapePaths(Collider2D collider, out bool closed)
    {
        closed = false;
        var edge = collider.TryCast<EdgeCollider2D>();
        if (edge)
        {
            return [ToWorld(collider, edge!.points)];
        }

        closed = true;
        var polygon = collider.TryCast<PolygonCollider2D>();
        if (polygon)
        {
            var paths = new List<List<Vector2>>();
            for (var i = 0; i < polygon!.pathCount; i++)
            {
                paths.Add(ToWorld(collider, polygon.GetPath(i)));
            }

            return paths;
        }

        var box = collider.TryCast<BoxCollider2D>();
        if (box)
        {
            var half = box!.size / 2f;
            return
            [
                ToWorld(collider, [
                    new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y),
                    new Vector2(half.x, half.y), new Vector2(-half.x, half.y)
                ])
            ];
        }

        closed = false;
        return null;
    }

    private static List<Vector2> ToWorld(Collider2D collider, IEnumerable<Vector2> points)
    {
        return points.Select(p => (Vector2)collider.transform.TransformPoint(p + collider.offset)).ToList();
    }

    private static void Notify(string key, string fallback)
    {
        var notification = Helpers.CreateAndShowNotification(MiraLocaleManager.Get(key, fallback), Color.white);
        notification.AdjustNotification();
    }

    private static string Point(Vector3 point) => $"[{Number(point.x)}, {Number(point.y)}]";

    private static string Point(Vector2 point) => $"[{Number(point.x)}, {Number(point.y)}]";

    private static string Number(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Bool(bool value) => value ? "true" : "false";

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
