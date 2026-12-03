using TMPro;
using Reactor.Utilities.Extensions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules;

/// <summary>
/// Code-drawn sprites and small helpers shared by the Dealer's prompt and wheel.
/// </summary>
public static class DealerUi
{
    public const int UiLayer = 5;

    /// <summary>
    /// The size of the tablet art.
    /// </summary>
    public static readonly Vector2 PromptSize = new(7.6f, 4.6f);
    public static readonly Vector2 ChoiceSize = new(2f, 1.5f);

    public static readonly Color Gold = new(0.94f, 0.76f, 0.31f, 1f);

    private const float PixelsPerUnit = 100f;
    private const int WheelPixels = 600;
    private const float InnerPocketEdge = 0.77f;

    private static readonly Dictionary<string, Sprite> Sprites = [];

    public static Color GetColor(DealerColor color) => color switch
    {
        DealerColor.Red => new Color(0.78f, 0.12f, 0.14f, 1f),
        DealerColor.Black => new Color(0.12f, 0.12f, 0.15f, 1f),
        _ => new Color(0.05f, 0.55f, 0.25f, 1f)
    };

    /// <summary>
    /// A colour for text, readable on the dark screen.
    /// </summary>
    public static Color GetTextColor(DealerColor color) => color switch
    {
        DealerColor.Red => new Color(1f, 0.35f, 0.35f, 1f),
        DealerColor.Black => new Color(0.75f, 0.77f, 0.82f, 1f),
        _ => new Color(0.35f, 0.95f, 0.5f, 1f)
    };

    /// <summary>
    /// Grows past the final size and settles back.
    /// </summary>
    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.7f * t * t * t + 1.7f * t * t;
    }

    /// <summary>
    /// White with a dark outline, so the renderer colour only tints the inside.
    /// </summary>
    public static Sprite GetChoice()
    {
        return GetOrCreate("Choice", () => CreateRoundedSprite(ChoiceSize, 0.2f,
            (_, depth) => depth < 0.05f ? Color.black : Color.white));
    }

    public static Sprite GetWhite()
    {
        return GetOrCreate("White", () => CreateSprite(4, 4, 4f, (_, _) => Color.white));
    }

    /// <summary>
    /// One unit wide white disc that fades out towards its edge.
    /// </summary>
    public static Sprite GetGlow()
    {
        return GetOrCreate("Glow", () => CreateSprite(128, 128, 128f, (x, y) =>
            new Color(1f, 1f, 1f, Mathf.Clamp01((0.5f - new Vector2(x, y).magnitude) * 8f))));
    }

    /// <summary>
    /// One unit wide ring of pockets with the zero at 12 o'clock. The numbers are added as text, and the art covers the edges.
    /// </summary>
    public static Sprite GetWheel()
    {
        return GetOrCreate("Wheel", () => CreateSprite(WheelPixels, WheelPixels, WheelPixels, ShadeWheel));
    }

    /// <summary>
    /// Creates a button. Its image has its own renderer: the one of the template uses the mask of the player list, so it
    /// would be invisible anywhere else.
    /// </summary>
    public static PassiveButton CreateButton(MeetingHud meeting, Transform parent, string objectName, Vector3 position, Vector2 size, Sprite sprite, Color color, out SpriteRenderer renderer)
    {
        // Same source object as MeetingMenu, so it comes with a configured PassiveButton and collider.
        var template = meeting.playerStates[0].Buttons.transform.Find("CancelButton").gameObject;
        var buttonObject = Object.Instantiate(template, parent);
        buttonObject.name = objectName;
        buttonObject.layer = UiLayer;
        for (var i = buttonObject.transform.childCount - 1; i >= 0; i--)
        {
            buttonObject.transform.GetChild(i).gameObject.DestroyImmediate();
        }

        buttonObject.transform.localPosition = position;
        buttonObject.transform.localScale = Vector3.one;

        buttonObject.GetComponent<SpriteRenderer>().enabled = false;
        renderer = CreateRenderer(buttonObject.transform, "Image", Vector3.zero, sprite, color);

        var boxCollider = buttonObject.GetComponent<BoxCollider2D>();
        boxCollider.size = size;
        boxCollider.offset = Vector2.zero;

        // Clicks would be limited to the player list as well.
        var button = buttonObject.GetComponent<PassiveButton>();
        button.ClickMask = null;
        button.OverrideOnClickListeners(() => { });
        button.OverrideOnMouseOverListeners(() => { });
        button.OverrideOnMouseOutListeners(() => { });
        buttonObject.SetActive(true);
        return button;
    }

    public static SpriteRenderer CreateRenderer(Transform parent, string name, Vector3 position, Sprite sprite, Color color)
    {
        var spriteObject = new GameObject(name) { layer = UiLayer };
        spriteObject.transform.SetParent(parent, false);
        spriteObject.transform.localPosition = position;

        var renderer = spriteObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        return renderer;
    }

    public static TextMeshPro CreateText(Transform parent, string name, Vector3 position, Vector2 size, float fontSize, string text)
    {
        var textObject = new GameObject(name) { layer = UiLayer };
        textObject.transform.SetParent(parent, false);

        var tmp = textObject.AddComponent<TextMeshPro>();
        tmp.font = HudManager.Instance.TaskPanel.taskText.font;
        tmp.fontMaterial = HudManager.Instance.TaskPanel.taskText.fontMaterial;
        tmp.rectTransform.sizeDelta = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 0.8f;
        tmp.fontSizeMax = fontSize;
        tmp.color = Color.white;
        tmp.text = text;

        // Adding the text replaces the Transform with a RectTransform, so this comes last.
        textObject.transform.localPosition = position;
        return tmp;
    }

    private static Color ShadeWheel(float x, float y)
    {
        // Share of the wheel's radius.
        var radius = new Vector2(x, y).magnitude * 2f;
        var color = GetWheelColor(x, y, radius);
        color.a = Mathf.Clamp01((1f - radius) * WheelPixels / 2f);
        return color;
    }

    private static Color GetWheelColor(float x, float y, float radius)
    {
        // Clockwise from 12 o'clock, in pockets.
        var pockets = (0.25f - Mathf.Atan2(y, x) / (2f * Mathf.PI) + 1f) * DealerWheel.PocketCount;
        var offset = pockets - Mathf.Round(pockets);
        if ((0.5f - Mathf.Abs(offset)) * radius * 2f * Mathf.PI / DealerWheel.PocketCount < 0.007f)
        {
            return Gold;
        }

        var color = GetColor(DealerWheel.GetColor(Mathf.RoundToInt(pockets) % DealerWheel.PocketCount));

        // The inner half, where the ball rests, is a shade darker.
        return radius < InnerPocketEdge ? Color.Lerp(color, Color.black, 0.35f) : color;
    }

    private static Sprite GetOrCreate(string key, Func<Sprite> create)
    {
        if (!Sprites.TryGetValue(key, out var sprite) || !sprite)
        {
            Sprites[key] = sprite = create();
        }

        return sprite;
    }

    /// <summary>
    /// Draws a rounded rectangle. <paramref name="shade"/> gets the position from the centre and the distance to the
    /// nearest edge, both in world units.
    /// </summary>
    private static Sprite CreateRoundedSprite(Vector2 size, float cornerRadius, Func<Vector2, float, Color> shade)
    {
        var width = Mathf.RoundToInt(size.x * PixelsPerUnit);
        var height = Mathf.RoundToInt(size.y * PixelsPerUnit);
        return CreateSprite(width, height, PixelsPerUnit, (x, y) =>
        {
            var cornerX = Mathf.Abs(x) - size.x / 2f + cornerRadius;
            var cornerY = Mathf.Abs(y) - size.y / 2f + cornerRadius;
            var outside = new Vector2(Mathf.Max(cornerX, 0f), Mathf.Max(cornerY, 0f)).magnitude;
            var depth = cornerRadius - outside - Mathf.Min(Mathf.Max(cornerX, cornerY), 0f);

            var color = shade(new Vector2(x, y), depth);
            color.a *= Mathf.Clamp01(depth * PixelsPerUnit + 0.5f);
            return color;
        });
    }

    /// <summary>
    /// Draws a sprite pixel by pixel. <paramref name="shade"/> gets the position from the centre in world units.
    /// </summary>
    private static Sprite CreateSprite(int width, int height, float pixelsPerUnit, Func<float, float, Color> shade)
    {
        var pixels = new Color[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                pixels[y * width + x] = shade((x + 0.5f - width / 2f) / pixelsPerUnit, (y + 0.5f - height / 2f) / pixelsPerUnit);
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(pixels);
        texture.Apply();

        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
