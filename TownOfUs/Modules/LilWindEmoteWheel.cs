using HarmonyLib;
using Rewired;
using TMPro;
using UnityEngine;

namespace TownOfUs.Modules;

/// <summary>
/// The emote wheel: hold its key, point at an emote and let go (or click) to play it. Pointing at the middle and
/// letting go closes it without doing anything. The emote that is playing is marked, and choosing it stops it.
/// </summary>
[HarmonyPatch]
public static class LilWindEmoteWheel
{
    private const float OuterRadius = 2.1f;
    private const float InnerRadius = 0.6f;
    private const float IconRadius = (OuterRadius + InnerRadius) / 2f;
    private const float IconScale = 0.32f;
    private const int PixelsPerUnit = 100;

    private static readonly Dictionary<string, Sprite> Sprites = [];

    private static GameObject? _root;
    private static SpriteRenderer? _highlight;
    private static TextMeshPro? _label;
    private static readonly List<Transform> Icons = [];
    private static int _hovered = -1;
    private static bool _wasHeld;

    public static bool IsOpen => _root;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void UpdatePostfix(HudManager __instance)
    {
        var held = IsKeyHeld();
        var pressed = held && !_wasHeld;
        _wasHeld = held;

        if (!IsOpen)
        {
            if (pressed && LilWindEmotes.CanEmoteNow())
            {
                Open(__instance);
            }

            return;
        }

        if (!LilWindEmotes.CanEmoteNow() || Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetMouseButtonDown(1))
        {
            Close();
            return;
        }

        UpdateHover();

        if (!held || Input.GetMouseButtonDown(0))
        {
            var chosen = _hovered;
            Close();
            if (chosen >= 0)
            {
                LilWindEmotes.TryStart(LilWindEmotes.All[chosen]);
            }
        }
    }

    private static bool IsKeyHeld()
    {
        var action = LilWindEmoteKeybinds.Wheel.RewiredInputAction;
        if (action == null || !ReInput.isReady)
        {
            return false;
        }

        var player = ReInput.players.GetPlayer(0);
        return player != null && player.GetButton(action.id);
    }

    private static void Open(HudManager hud)
    {
        // The Puppeteer emotes with the player they control, so the wheel shows that player.
        var local = LilWindEmotes.GetEmoteTarget();
        _root = new GameObject("LilWindEmoteWheel") { layer = DealerUi.UiLayer };
        _root.transform.SetParent(hud.transform, false);
        _root.transform.localPosition = new Vector3(0f, 0f, -80f);

        var count = LilWindEmotes.All.Length;
        DealerUi.CreateRenderer(_root.transform, "Ring", Vector3.zero, GetRing(count), Color.white);
        _highlight = DealerUi.CreateRenderer(_root.transform, "Highlight", new Vector3(0f, 0f, -0.1f), GetSector(count),
            new Color(1f, 1f, 1f, 0.22f));
        _highlight.enabled = false;

        // Drawn in the player's own colours, like the emote itself.
        var material = local && local.cosmetics && local.cosmetics.currentBodySprite != null
            ? local.cosmetics.currentBodySprite.BodySprite.material
            : null;
        var playing = LilWindEmotes.GetCurrent(local);

        Icons.Clear();
        for (var i = 0; i < count; i++)
        {
            var emote = LilWindEmotes.All[i];
            var angle = AngleOf(i, count) * Mathf.Deg2Rad;
            var icon = new GameObject($"Icon_{emote}") { layer = DealerUi.UiLayer };
            icon.transform.SetParent(_root.transform, false);
            icon.transform.localPosition = new Vector3(Mathf.Cos(angle) * IconRadius, Mathf.Sin(angle) * IconRadius, -0.2f);
            icon.transform.localScale = Vector3.one * IconScale;

            if (playing == emote)
            {
                DealerUi.CreateRenderer(icon.transform, "Playing", new Vector3(0f, 0f, 0.05f), DealerUi.GetGlow(),
                    new Color(1f, 0.85f, 0.3f, 0.55f)).transform.localScale = Vector3.one * 3.6f;
            }

            var (back, shine, front) = LilWindEmotes.GetIcon(emote);
            var backRenderer = DealerUi.CreateRenderer(icon.transform, "Back", Vector3.zero, back, Color.white);
            DealerUi.CreateRenderer(icon.transform, "Shine", new Vector3(0f, 0f, -0.01f), shine, Color.white);
            SpriteRenderer? frontRenderer = null;
            if (front)
            {
                frontRenderer = DealerUi.CreateRenderer(icon.transform, "Front", new Vector3(0f, 0f, -0.02f), front!, Color.white);
            }

            if (material)
            {
                backRenderer.sharedMaterial = material;
                if (frontRenderer)
                {
                    frontRenderer!.sharedMaterial = material;
                }
            }

            Icons.Add(icon.transform);
        }

        _label = DealerUi.CreateText(_root.transform, "Label", new Vector3(0f, 0f, -0.3f), new Vector2(1.1f, 0.6f), 2.2f,
            string.Empty);
        _label.enableWordWrapping = false;

        _hovered = -1;
        UpdateHover();
    }

    private static void Close()
    {
        if (_root)
        {
            UnityEngine.Object.Destroy(_root);
        }

        _root = null;
        _highlight = null;
        _label = null;
        Icons.Clear();
        _hovered = -1;
    }

    private static void UpdateHover()
    {
        var camera = Camera.main;
        if (!_root || !camera)
        {
            return;
        }

        var mouse = camera!.ScreenToWorldPoint(Input.mousePosition);
        var offset = (Vector2)(mouse - _root!.transform.position) / _root.transform.lossyScale.x;
        var count = LilWindEmotes.All.Length;

        _hovered = -1;
        if (offset.magnitude >= InnerRadius * 0.8f)
        {
            // Clockwise from 12 o'clock, in sectors.
            var turn = (90f - Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg + 360f + 180f / count) % 360f;
            _hovered = Mathf.Clamp(Mathf.FloorToInt(turn / (360f / count)), 0, count - 1);
        }

        if (_highlight)
        {
            _highlight!.enabled = _hovered >= 0;
            if (_hovered >= 0)
            {
                _highlight.transform.localRotation = Quaternion.Euler(0f, 0f, AngleOf(_hovered, count) - 90f);
            }
        }

        for (var i = 0; i < Icons.Count; i++)
        {
            var target = IconScale * (i == _hovered ? 1.18f : 1f);
            var icon = Icons[i];
            icon.localScale = Vector3.Lerp(icon.localScale, Vector3.one * target, Mathf.Clamp01(Time.deltaTime * 18f));
        }

        if (_label)
        {
            var local = LilWindEmotes.GetEmoteTarget();
            if (_hovered < 0)
            {
                _label!.text = "<color=#BBBBBB>Emotki</color>";
            }
            else
            {
                var emote = LilWindEmotes.All[_hovered];
                _label!.text = LilWindEmotes.GetCurrent(local) == emote
                    ? $"<b>{LilWindEmotes.GetName(emote)}</b>\n<size=60%><color=#FFD24D>Stop</color></size>"
                    : $"<b>{LilWindEmotes.GetName(emote)}</b>";
            }
        }
    }

    // The middle of sector i, in degrees from the +x axis: the first one at 12 o'clock, then clockwise.
    private static float AngleOf(int index, int count) => 90f - index * 360f / count;

    /// <summary>A dark see-through ring with thin lines between the sectors.</summary>
    private static Sprite GetRing(int count)
    {
        return GetOrCreate($"Ring{count}", () => CreateSprite(OuterRadius, (x, y) =>
        {
            var radius = new Vector2(x, y).magnitude;
            var inside = Mathf.Clamp01((OuterRadius - radius) * PixelsPerUnit) * Mathf.Clamp01((radius - InnerRadius) * PixelsPerUnit);
            if (inside <= 0f)
            {
                return Color.clear;
            }

            // A light rim on both edges.
            var edge = Mathf.Min(OuterRadius - radius, radius - InnerRadius);
            if (edge < 0.035f)
            {
                return new Color(1f, 1f, 1f, 0.55f * inside);
            }

            // Thin lines between the sectors.
            if (count > 1)
            {
                var turn = (90f - Mathf.Atan2(y, x) * Mathf.Rad2Deg + 360f + 180f / count) % (360f / count);
                var distance = Mathf.Min(turn, 360f / count - turn) * Mathf.Deg2Rad * radius;
                if (distance < 0.015f)
                {
                    return new Color(1f, 1f, 1f, 0.35f * inside);
                }
            }

            return new Color(0.06f, 0.07f, 0.1f, 0.55f * inside);
        }));
    }

    /// <summary>One sector of the ring, pointing up; it is turned to the emote under the mouse.</summary>
    private static Sprite GetSector(int count)
    {
        return GetOrCreate($"Sector{count}", () => CreateSprite(OuterRadius, (x, y) =>
        {
            var radius = new Vector2(x, y).magnitude;
            if (radius > OuterRadius || radius < InnerRadius)
            {
                return Color.clear;
            }

            var fromTop = Mathf.Abs(Mathf.DeltaAngle(90f, Mathf.Atan2(y, x) * Mathf.Rad2Deg));
            return fromTop <= 180f / count ? Color.white : Color.clear;
        }));
    }

    private static Sprite GetOrCreate(string key, Func<Sprite> create)
    {
        if (!Sprites.TryGetValue(key, out var sprite) || !sprite)
        {
            Sprites[key] = sprite = create();
        }

        return sprite;
    }

    private static Sprite CreateSprite(float radius, Func<float, float, Color> shade)
    {
        var size = Mathf.CeilToInt(radius * 2f * PixelsPerUnit);
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                pixels[y * size + x] = shade((x + 0.5f - size / 2f) / PixelsPerUnit, (y + 0.5f - size / 2f) / PixelsPerUnit);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels(pixels);
        texture.Apply();

        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
