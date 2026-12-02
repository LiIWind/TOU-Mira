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
    private static Sprite _whiteSprite;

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
        CreateButton(meeting, "Panel", Vector3.zero, new Vector2(6.4f, 3.2f), new Color(0.04f, 0.1f, 0.08f, 0.97f));

        CreateText("Title", new Vector3(0f, 1.2f, -2f), new Vector2(6f, 0.5f), 3f,
            $"<b>{TownOfUsColors.Dealer.ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptTitle")}</color></b>");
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
        var button = CreateButton(meeting, kind.ToString(), new Vector3(x, -0.3f, -1f), new Vector2(2.9f, 1.5f), color);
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
    private PassiveButton CreateButton(MeetingHud meeting, string objectName, Vector3 position, Vector2 size, Color color)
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
        buttonObject.transform.localScale = new Vector3(size.x, size.y, 1f);

        var spriteRenderer = buttonObject.GetComponent<SpriteRenderer>();
        spriteRenderer.drawMode = SpriteDrawMode.Simple;
        spriteRenderer.maskInteraction = SpriteMaskInteraction.None;
        spriteRenderer.sprite = GetWhiteSprite();
        spriteRenderer.color = color;

        var boxCollider = buttonObject.GetComponent<BoxCollider2D>();
        boxCollider.size = Vector2.one;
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

    [HideFromIl2Cpp]
    private static Sprite GetWhiteSprite()
    {
        if (_whiteSprite)
        {
            return _whiteSprite;
        }

        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixels(Enumerable.Repeat(Color.white, 16).ToArray());
        texture.Apply();
        _whiteSprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        _whiteSprite.hideFlags = HideFlags.HideAndDontSave;
        return _whiteSprite;
    }
}
