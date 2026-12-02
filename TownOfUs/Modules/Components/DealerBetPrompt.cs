using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.Extensions;
using TMPro;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Modules.Components;

/// <summary>
/// The Dealer's target picks a bet here. There is no way to decline.
/// Deliberately not a <see cref="Minigame"/>: those are closed for everyone whenever somebody dies in a meeting.
/// </summary>
[RegisterInIl2Cpp]
public sealed class DealerBetPrompt(IntPtr cppPtr) : MonoBehaviour(cppPtr)
{
    private const int UiLayer = 5;

    private static DealerBetPrompt _active;
    private const float PixelsPerUnit = 100f;

    private static readonly Vector2 TabletSize = new(7f, 3.9f);
    private static readonly Vector2 ChoiceSize = new(2.9f, 1.5f);

    private static Sprite _tabletSprite;
    private static Sprite _choiceSprite;

    private TextMeshPro _timerText;
    private float _timeLeft;
    private bool _chosen;

    [HideFromIl2Cpp]
    public static void Open(MeetingHud meeting)
    {
        CloseActive();

        var root = new GameObject("DealerBetPrompt") { layer = UiLayer };
        root.transform.SetParent(meeting.transform, false);
        root.transform.localPosition = new Vector3(0f, 0f, -60f);

        _active = root.AddComponent<DealerBetPrompt>();
        _active.Build(meeting);
    }

    [HideFromIl2Cpp]
    public static void CloseActive()
    {
        if (_active)
        {
            _active.gameObject.Destroy();
        }

        _active = null!;
    }

    public void Update()
    {
        if (_chosen)
        {
            return;
        }

        _timeLeft -= Time.deltaTime;
        if (_timeLeft <= 0f)
        {
            Choose(DealerBets.GetRandomKind());
            return;
        }

        if (_timerText)
        {
            _timerText.text = MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptTimer")
                .Replace("<seconds>", Mathf.CeilToInt(_timeLeft).ToString(TownOfUsPlugin.Culture));
        }
    }

    [HideFromIl2Cpp]
    private void Build(MeetingHud meeting)
    {
        var options = OptionGroupSingleton<DealerOptions>.Instance;
        _timeLeft = options.ChoiceTimeout;

        // The panel is a button without an action, so clicks do not reach the vote areas behind it.
        CreateButton(meeting, "Panel", Vector3.zero, TabletSize, GetTabletSprite(), Color.white);

        CreateText("Title", new Vector3(0f, 1.2f, -2f), new Vector2(6f, 0.5f), 3f,
            $"<b>{Color.Lerp(TownOfUsColors.Dealer, Color.white, 0.5f).ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptTitle")}</color></b>");
        CreateText("Info", new Vector3(0f, 0.75f, -2f), new Vector2(6f, 0.5f), 1.7f,
            MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptInfo"));
        _timerText = CreateText("Timer", new Vector3(0f, -1.35f, -2f), new Vector2(6f, 0.4f), 1.7f, string.Empty);

        var allIn = options.AllInOptionEnabled;
        CreateChoice(meeting, DealerBetKind.Normal, allIn ? -1.55f : 0f, new Color(0f, 0.4f, 0.3f, 1f));
        if (allIn)
        {
            CreateChoice(meeting, DealerBetKind.AllIn, 1.55f, new Color(0.5f, 0.1f, 0.1f, 1f));
        }
    }

    [HideFromIl2Cpp]
    private void CreateChoice(MeetingHud meeting, DealerBetKind kind, float x, Color color)
    {
        var button = CreateButton(meeting, kind.ToString(), new Vector3(x, -0.3f, -1f), ChoiceSize, GetChoiceSprite(), color);
        var spriteRenderer = button.GetComponent<SpriteRenderer>();
        button.OverrideOnClickListeners(() => Choose(kind));
        button.OverrideOnMouseOverListeners(() => spriteRenderer.color = Color.Lerp(color, Color.white, 0.25f));
        button.OverrideOnMouseOutListeners(() => spriteRenderer.color = color);

        CreateText($"{kind}Label", new Vector3(x, 0.15f, -2f), new Vector2(2.7f, 0.4f), 2.2f,
            $"<b>{MiraLocaleManager.Get($"TownOfUsMira.Role.DealerBet{kind}")}</b>");
        CreateText($"{kind}Info", new Vector3(x, -0.5f, -2f), new Vector2(2.7f, 0.9f), 1.5f,
            MiraLocaleManager.Get($"TownOfUsMira.Role.DealerBet{kind}Info"));
    }

    [HideFromIl2Cpp]
    private PassiveButton CreateButton(MeetingHud meeting, string objectName, Vector3 position, Vector2 size, Sprite sprite, Color color)
    {
        // Same source object as MeetingMenu, so it comes with a configured PassiveButton and collider.
        var template = meeting.playerStates[0].Buttons.transform.Find("CancelButton").gameObject;
        var buttonObject = Instantiate(template, transform);
        buttonObject.name = objectName;
        buttonObject.layer = UiLayer;
        for (var i = buttonObject.transform.childCount - 1; i >= 0; i--)
        {
            buttonObject.transform.GetChild(i).gameObject.DestroyImmediate();
        }

        buttonObject.transform.localPosition = position;
        buttonObject.transform.localScale = Vector3.one;

        var spriteRenderer = buttonObject.GetComponent<SpriteRenderer>();
        spriteRenderer.drawMode = SpriteDrawMode.Simple;
        spriteRenderer.maskInteraction = SpriteMaskInteraction.None;
        spriteRenderer.sprite = sprite;
        spriteRenderer.color = color;

        var boxCollider = buttonObject.GetComponent<BoxCollider2D>();
        boxCollider.size = size;
        boxCollider.offset = Vector2.zero;

        var button = buttonObject.GetComponent<PassiveButton>();
        button.OverrideOnClickListeners(() => { });
        button.OverrideOnMouseOverListeners(() => { });
        button.OverrideOnMouseOutListeners(() => { });
        buttonObject.SetActive(true);
        return button;
    }

    [HideFromIl2Cpp]
    private TextMeshPro CreateText(string objectName, Vector3 position, Vector2 size, float fontSize, string text)
    {
        var textObject = new GameObject(objectName) { layer = UiLayer };
        textObject.transform.SetParent(transform, false);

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

    [HideFromIl2Cpp]
    private void Choose(DealerBetKind kind)
    {
        if (_chosen)
        {
            return;
        }

        _chosen = true;
        if (DealerBets.IsPending(PlayerControl.LocalPlayer.PlayerId))
        {
            DealerRole.RpcChooseBet(PlayerControl.LocalPlayer, (byte)kind);
        }

        CloseActive();
    }

    /// <summary>
    /// A tablet with a solid casing and a see-through screen, so the meeting stays visible behind it.
    /// </summary>
    [HideFromIl2Cpp]
    private static Sprite GetTabletSprite()
    {
        if (!_tabletSprite)
        {
            var outline = new Color(0.05f, 0.06f, 0.08f, 1f);
            var casing = new Color(0.36f, 0.42f, 0.48f, 1f);
            var screen = new Color(0.02f, 0.09f, 0.08f, 0.8f);
            var glare = new Color(0.1f, 0.22f, 0.2f, 0.8f);

            _tabletSprite = CreateRoundedSprite(TabletSize, 0.4f, (position, depth) =>
            {
                if (depth < 0.06f || depth is > 0.24f and < 0.29f)
                {
                    return outline;
                }

                if (depth <= 0.24f)
                {
                    return casing;
                }

                // Two slanted reflections across the glass.
                var slant = position.x + position.y * 0.6f;
                return slant is > 1.5f and < 2.1f or > 2.3f and < 2.5f ? glare : screen;
            });
        }

        return _tabletSprite;
    }

    /// <summary>
    /// White with a dark outline, so the renderer colour only tints the inside.
    /// </summary>
    [HideFromIl2Cpp]
    private static Sprite GetChoiceSprite()
    {
        if (!_choiceSprite)
        {
            _choiceSprite = CreateRoundedSprite(ChoiceSize, 0.2f,
                (_, depth) => depth < 0.05f ? Color.black : Color.white);
        }

        return _choiceSprite;
    }

    /// <summary>
    /// Draws a rounded rectangle. <paramref name="shade"/> gets the position from the centre and the distance to the
    /// nearest edge, both in world units.
    /// </summary>
    [HideFromIl2Cpp]
    private static Sprite CreateRoundedSprite(Vector2 size, float cornerRadius, Func<Vector2, float, Color> shade)
    {
        var width = Mathf.RoundToInt(size.x * PixelsPerUnit);
        var height = Mathf.RoundToInt(size.y * PixelsPerUnit);
        var pixels = new Color[width * height];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var position = new Vector2((x + 0.5f - width / 2f) / PixelsPerUnit, (y + 0.5f - height / 2f) / PixelsPerUnit);
                var cornerX = Mathf.Abs(position.x) - size.x / 2f + cornerRadius;
                var cornerY = Mathf.Abs(position.y) - size.y / 2f + cornerRadius;
                var outside = new Vector2(Mathf.Max(cornerX, 0f), Mathf.Max(cornerY, 0f)).magnitude;
                var depth = cornerRadius - outside - Mathf.Min(Mathf.Max(cornerX, cornerY), 0f);

                var color = shade(position, depth);
                color.a *= Mathf.Clamp01(depth * PixelsPerUnit + 0.5f);
                pixels[y * width + x] = color;
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(pixels);
        texture.Apply();

        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
