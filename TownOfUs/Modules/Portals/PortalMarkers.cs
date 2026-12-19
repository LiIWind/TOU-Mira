using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules.Portals;

internal sealed class PortalMarkers
{
    private readonly List<GameObject> roots = [];
    private readonly List<Sprite> sprites = [];

    internal void Add(PlayerControl owner, Vector2 feet, float radius, bool blue)
    {
        if (!owner.AmOwner || owner != PlayerControl.LocalPlayer) return;

        var root = new GameObject(blue ? "Portal A" : "Portal B");
        roots.Add(root);
        var halfHeight = radius / .62f;
        root.transform.position = new Vector3(feet.x, feet.y + halfHeight, feet.y / 1000f + .001f);
        root.transform.localScale = new Vector3(radius, halfHeight, 1);
        var swirl = new GameObject("Vortex");
        swirl.transform.SetParent(root.transform, false);
        var renderer = swirl.AddComponent<SpriteRenderer>();
        var sprite = CreateVortex(blue);
        sprites.Add(sprite);
        renderer.sprite = sprite;
    }

    // Only the vortex rotates. The upright rim stays anchored at the player's feet.
    internal void Animate()
    {
        for (var i = 0; i < roots.Count; i++)
        {
            if (roots[i]) roots[i].transform.GetChild(0).localRotation =
                Quaternion.Euler(0, 0, Time.time * (i == 0 ? 85 : -85));
        }
    }

    private static Sprite CreateVortex(bool blue)
    {
        const int size = 160;
        const float scale = 60f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        var tint = blue ? new Color(.02f, .52f, 1) : new Color(1, .32f, .015f);
        var core = blue ? new Color(.66f, .98f, 1) : new Color(1, .95f, .55f);
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = (i % size + .5f - size / 2) / scale;
            var y = (i / size + .5f - size / 2) / scale;
            var r = MathF.Sqrt(x * x + y * y);
            var angle = MathF.Atan2(y, x);
            var wave = MathF.Sin(5 * angle + 13 * r) + .5f * MathF.Sin(11 * angle - 20 * r);
            var d = MathF.Abs(r - 1 + .014f * wave);
            var streak = MathF.Pow(MathF.Max(0, MathF.Cos(7 * angle + 38 * r)), 10);
            var glow = MathF.Exp(-d * 9);
            var color = Color.Lerp(tint * (.07f + .25f * r * streak), tint, glow * 2);
            color = Color.Lerp(color, core, MathF.Exp(-d * d * 650) + streak * glow * .8f);
            color.a = r < 1 ? .97f : Mathf.Clamp01((glow - .045f) * (2 + streak));
            pixels[i] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), scale, 0, SpriteMeshType.FullRect);
    }

    internal void Clear()
    {
        foreach (var root in roots) if (root) Object.Destroy(root);
        foreach (var sprite in sprites)
        {
            if (!sprite) continue;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
        roots.Clear();
        sprites.Clear();
    }
}
