using System.Runtime.InteropServices;
using HarmonyLib;
using Reactor.Utilities.Extensions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules.PolusYule;

[HarmonyPatch]
internal static class PolusYulePatch
{
    private const string Tiles = "TownOfUs.Resources.LilWind.YuleTiles.bin";
    private static readonly Dictionary<int, List<Object>> Owned = new();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    private static void Apply(ShipStatus __instance)
    {
        if (__instance.Type != ShipStatus.MapType.Pb) return;

        var owned = new List<Object>();
        if (!Owned.TryAdd(__instance.GetInstanceID(), owned)) return;

        try
        {
            using var stream = typeof(PolusYulePatch).Assembly.GetManifestResourceStream(Tiles)
                               ?? throw new FileNotFoundException(Tiles);
            var fabric = new YuleFabric(stream.ReadFully());
            var textures = new Dictionary<int, Texture2D?>();
            var sprites = new Dictionary<int, Sprite?>();
            var count = 0;
            foreach (var renderer in __instance.GetComponentsInChildren<SpriteRenderer>(true))
            {
                var source = renderer.sprite;
                if (!source || renderer.drawMode != SpriteDrawMode.Simple || source.packed) continue;

                var id = source.GetInstanceID();
                if (!sprites.TryGetValue(id, out var sprite))
                {
                    sprites[id] = null;
                    var atlas = source.texture;
                    if (!atlas || !YuleFabric.Supports(atlas.name, atlas.width, atlas.height, source.name)) continue;

                    try
                    {
                        Vector2[] vertices = source.vertices;
                        if (!Project(source, atlas, vertices)) continue;

                        var key = atlas.GetInstanceID();
                        if (!textures.TryGetValue(key, out var texture))
                        {
                            textures[key] = null;
                            texture = WeaveTexture(atlas, fabric, owned);
                            textures[key] = texture;
                        }
                        if (texture == null) continue;

                        var rect = source.rect;
                        var pivot = new Vector2(source.pivot.x / rect.width, source.pivot.y / rect.height);
                        sprite = Sprite.Create(texture, rect, pivot, source.pixelsPerUnit, 0,
                            SpriteMeshType.FullRect, source.border);
                        owned.Add(sprite);
                        sprite.OverrideGeometry(vertices, source.triangles);
                        sprite.name = source.name;
                        sprites[id] = sprite;
                    }
                    catch (Exception ex)
                    {
                        Warning($"[Polus Yule] Skipping {atlas.name}/{source.name}: {ex.Message}");
                        continue;
                    }
                }

                if (sprite == null) continue;
                renderer.sprite = sprite;
                count++;
            }

            var ground = FrostGround(__instance, owned);
            Info($"[Polus Yule] Replaced {count} sprites on {textures.Values.Count(t => t != null)} textures. Ground: {ground}");
        }
        catch (Exception ex)
        {
            Warning($"[Polus Yule] {ex}");
        }
    }

    // Tight sprites can have overlapping rectangles. Keep their original triangles and
    // convert local vertices into the rect-relative pixels required by OverrideGeometry.
    private static bool Project(Sprite source, Texture2D atlas, Span<Vector2> vertices)
    {
        var rect = source.rect;
        // Single-room sheets use Unity's implicit UV transform. Their stored UVs can be zero.
        bool whole = rect.width == atlas.width && rect.height == atlas.height;
        Vector2[]? uv = whole ? null : source.uv;
        if (vertices.Length == 0 || (uv != null && uv.Length != vertices.Length)) return false;
        var pivot = source.pivot;
        var scale = source.pixelsPerUnit;
        var width = atlas.width;
        var height = atlas.height;
        for (var i = 0; i < vertices.Length; ++i)
        {
            var point = vertices[i] * scale + pivot;
            if (uv != null && (Mathf.Abs(uv[i].x * width - rect.x - point.x) > .5f ||
                Mathf.Abs(uv[i].y * height - rect.y - point.y) > .5f)) return false;
            vertices[i] = new Vector2(Mathf.Clamp(point.x, 0f, rect.width), Mathf.Clamp(point.y, 0f, rect.height));
        }
        return true;
    }

    private static Texture2D WeaveTexture(Texture2D atlas, YuleFabric fabric, List<Object> owned)
    {
        var mips = atlas.mipmapCount > 1;
        var texture = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, mips, !atlas.isDataSRGB);
        owned.Add(texture);
        texture.name = atlas.name;
        texture.filterMode = atlas.filterMode;
        texture.wrapModeU = atlas.wrapModeU;
        texture.wrapModeV = atlas.wrapModeV;
        if (atlas.isReadable)
        {
            texture.SetPixels32(atlas.GetPixels32());
        }
        else
        {
            var previous = RenderTexture.active;
            var temp = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32,
                atlas.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            try
            {
                Graphics.Blit(atlas, temp);
                RenderTexture.active = temp;
                texture.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temp);
            }
        }

        // Work in the new texture's CPU buffer. Its level zero is contiguous RGBA32
        // and stays valid until Apply uploads it and releases the CPU copy.
        var size = checked(texture.width * texture.height * 4);
        var data = texture.GetWritableImageData(0);
        if (data == IntPtr.Zero || texture.GetRawImageDataSize() < (ulong)size)
            throw new InvalidOperationException("Incomplete RGBA32 texture");
        unsafe
        {
            fabric.Weave(atlas.name, texture.width, new Span<byte>(data.ToPointer(), size));
        }
        texture.Apply(mips, true);
        return texture;
    }

    private static bool FrostGround(ShipStatus ship, List<Object> owned)
    {
        foreach (var filter in ship.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.name != "Background") continue;
            var mesh = filter.sharedMesh;
            if (!mesh || mesh.name != "Ground" || !mesh.isReadable || mesh.vertexCount != 60010) continue;
            Color32[] colors = mesh.colors32;
            if (colors.Length != mesh.vertexCount) continue;

            YuleFabric.Frost(MemoryMarshal.AsBytes(colors.AsSpan()));
            var copy = Object.Instantiate(mesh);
            owned.Add(copy);
            copy.colors32 = colors;
            filter.sharedMesh = copy;
            return true;
        }
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.OnDestroy))]
    private static void Release(ShipStatus __instance)
    {
        if (!Owned.Remove(__instance.GetInstanceID(), out var owned)) return;
        for (var i = owned.Count - 1; i >= 0; --i)
        {
            if (owned[i]) Object.Destroy(owned[i]);
        }
    }
}
