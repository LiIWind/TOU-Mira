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
/// The Dealer's target picks a colour here. There is no way to decline.
/// Deliberately not a <see cref="Minigame"/>: those are closed for everyone whenever somebody dies in a meeting.
/// </summary>
[RegisterInIl2Cpp]
public sealed class DealerBetPrompt(IntPtr cppPtr) : MonoBehaviour(cppPtr)
{
    private const float IntroSeconds = 0.35f;
    private const float HurrySeconds = 5f;

    private static DealerBetPrompt _active;

    private TextMeshPro _timerText;
    private float _elapsed;
    private float _timeLeft;
    private bool _chosen;

    [HideFromIl2Cpp]
    public static void Open(MeetingHud meeting)
    {
        CloseActive();

        var root = new GameObject("DealerBetPrompt") { layer = DealerUi.UiLayer };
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

        // Opens with a small overshoot.
        _elapsed += Time.deltaTime;
        var scale = DealerUi.EaseOutBack(_elapsed / IntroSeconds);
        transform.localScale = new Vector3(scale, scale, 1f);

        _timeLeft -= Time.deltaTime;
        if (_timeLeft <= 0f)
        {
            Choose(DealerWheel.GetRandomChoice());
            return;
        }

        if (_timerText)
        {
            _timerText.text = MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptTimer")
                .Replace("<seconds>", Mathf.CeilToInt(_timeLeft).ToString(TownOfUsPlugin.Culture));

            // The last seconds pulse in red.
            var hurry = _timeLeft < HurrySeconds ? Mathf.Abs(Mathf.Sin(_timeLeft * Mathf.PI)) : 0f;
            _timerText.color = Color.Lerp(Color.white, Color.red, hurry);
            _timerText.transform.localScale = Vector3.one * (1f + 0.2f * hurry);
        }
    }

    [HideFromIl2Cpp]
    private void Build(MeetingHud meeting)
    {
        var options = OptionGroupSingleton<DealerOptions>.Instance;
        _timeLeft = options.ChoiceTimeout;

        // The panel is a button without an action, so clicks do not reach the vote areas behind it.
        CreateButton(meeting, "Panel", Vector3.zero, DealerUi.PromptSize, DealerUi.GetTablet(DealerUi.PromptSize), Color.white);

        DealerUi.CreateText(transform, "Title", new Vector3(0f, 1.2f, -2f), new Vector2(6f, 0.5f), 3f,
            $"<b>{Color.Lerp(TownOfUsColors.Dealer, Color.white, 0.5f).ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptTitle")}</color></b>");
        DealerUi.CreateText(transform, "Info", new Vector3(0f, 0.75f, -2f), new Vector2(6f, 0.5f), 1.7f,
            MiraLocaleManager.Get("TownOfUsMira.Role.DealerPromptInfo"));
        _timerText = DealerUi.CreateText(transform, "Timer", new Vector3(0f, -1.35f, -2f), new Vector2(6f, 0.4f), 1.7f, string.Empty);

        DealerColor[] colors = options.GreenBetEnabled
            ? [DealerColor.Red, DealerColor.Green, DealerColor.Black]
            : [DealerColor.Red, DealerColor.Black];
        for (var i = 0; i < colors.Length; i++)
        {
            CreateChoice(meeting, colors[i], (i - (colors.Length - 1) / 2f) * 2.12f);
        }

        transform.localScale = Vector3.zero;
    }

    [HideFromIl2Cpp]
    private void CreateChoice(MeetingHud meeting, DealerColor choice, float x)
    {
        var color = DealerUi.GetColor(choice);
        var button = CreateButton(meeting, choice.ToString(), new Vector3(x, -0.3f, -1f), DealerUi.ChoiceSize, DealerUi.GetChoice(), color);
        var spriteRenderer = button.GetComponent<SpriteRenderer>();
        button.OverrideOnClickListeners(() => Choose(choice));
        button.OverrideOnMouseOverListeners(() =>
        {
            spriteRenderer.color = Color.Lerp(color, Color.white, 0.25f);
            spriteRenderer.transform.localScale = Vector3.one * 1.06f;
        });
        button.OverrideOnMouseOutListeners(() =>
        {
            spriteRenderer.color = color;
            spriteRenderer.transform.localScale = Vector3.one;
        });

        var info = choice is DealerColor.Green ? "DealerChoiceGreenInfo" : "DealerChoiceInfo";
        DealerUi.CreateText(transform, $"{choice}Label", new Vector3(x, 0.15f, -2f), new Vector2(1.8f, 0.4f), 2.4f,
            $"<b>{MiraLocaleManager.Get($"TownOfUsMira.Role.DealerColor{choice}")}</b>");
        DealerUi.CreateText(transform, $"{choice}Info", new Vector3(x, -0.5f, -2f), new Vector2(1.75f, 0.85f), 1.5f,
            MiraLocaleManager.Get($"TownOfUsMira.Role.{info}"));
    }

    [HideFromIl2Cpp]
    private PassiveButton CreateButton(MeetingHud meeting, string objectName, Vector3 position, Vector2 size, Sprite sprite, Color color)
    {
        // Same source object as MeetingMenu, so it comes with a configured PassiveButton and collider.
        var template = meeting.playerStates[0].Buttons.transform.Find("CancelButton").gameObject;
        var buttonObject = Instantiate(template, transform);
        buttonObject.name = objectName;
        buttonObject.layer = DealerUi.UiLayer;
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
    private void Choose(DealerColor choice)
    {
        if (_chosen)
        {
            return;
        }

        _chosen = true;
        if (DealerBets.IsOpen(PlayerControl.LocalPlayer.PlayerId))
        {
            DealerRole.RpcChooseBet(PlayerControl.LocalPlayer, (byte)choice);
        }

        CloseActive();
    }
}
