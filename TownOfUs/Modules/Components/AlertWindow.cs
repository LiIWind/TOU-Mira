using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.Extensions;
using TMPro;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;
using UnityEngine.Events;

namespace TownOfUs.Modules.Components;

/// <summary>
/// The Alert types their message here. A <see cref="Minigame"/>, so the player stands still and cannot use anything else.
/// </summary>
[RegisterInIl2Cpp]
public sealed class AlertWindow(IntPtr cppPtr) : Minigame(cppPtr)
{
    private static AlertWindow _active;
    private static bool _enterMayBeHeld;

    private Action<string> _onSend;
    private TextMeshPro _messageText;
    private TextMeshPro _countText;
    private string _message = string.Empty;
    private int _openedFrame;
    private bool _closed;

    public static bool IsOpen => _active;

    /// <summary>
    /// The host's shortcuts are Enter, Shift and a letter, so they stay off until the Enter that sent the message is released.
    /// </summary>
    [HideFromIl2Cpp]
    public static bool BlocksShortcuts()
    {
        _enterMayBeHeld = _enterMayBeHeld && Input.GetKey(KeyCode.Return);
        return _active || _enterMayBeHeld;
    }

    [HideFromIl2Cpp]
    public static void Open(Action<string> onSend)
    {
        if (_active)
        {
            return;
        }

        var root = new GameObject("AlertWindow") { layer = DealerUi.UiLayer };
        root.transform.SetParent(HudManager.Instance.transform, false);
        root.transform.localPosition = new Vector3(0f, 0f, -60f);

        _active = root.AddComponent<AlertWindow>();
        _active._onSend = onSend;
        _active._openedFrame = Time.frameCount;
        _active.Build();
        Instance = _active;
    }

    public void Update()
    {
        if (_closed)
        {
            return;
        }

        if (MeetingHud.Instance || ExileController.Instance || !PlayerControl.LocalPlayer ||
            PlayerControl.LocalPlayer.HasDied() || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        // The key that opened the window is not a part of the message.
        if (Time.frameCount <= _openedFrame + 1)
        {
            return;
        }

        foreach (var character in Input.inputString)
        {
            if (character == '\b')
            {
                if (_message.Length > 0)
                {
                    _message = _message[..^(char.IsLowSurrogate(_message[^1]) ? 2 : 1)];
                }
            }
            else if (character is '\n' or '\r')
            {
                Send();
                if (_closed)
                {
                    return;
                }
            }
            else
            {
                _message = AlertRole.CleanMessage(_message + character);
            }
        }

        Refresh();
    }

    // The base version plays the animation and the sounds of a prefab, which this window does not have.
    // Instance is kept: some callers close twice in a row, and it counts as null once the object is gone.
    public override void Close()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        _enterMayBeHeld = true;
        gameObject.Destroy();
    }

    [HideFromIl2Cpp]
    private void Send()
    {
        if (!_closed && !string.IsNullOrWhiteSpace(_message))
        {
            Close();
            _onSend(_message.Trim());
        }
    }

    [HideFromIl2Cpp]
    private void Build()
    {
        CreateBox("Border", new Vector3(0f, 0f, 0f), new Vector2(5.1f, 2.9f), TownOfUsColors.Alert);

        // A button without an action, so clicks do not reach anything behind the window.
        CreateButton("Background", new Vector3(0f, 0f, -0.1f), new Vector2(5f, 2.8f), new Color(0.1f, 0.1f, 0.13f, 1f), () => { });
        CreateBox("Field", new Vector3(0f, 0.35f, -0.2f), new Vector2(4.5f, 0.6f), new Color(0.22f, 0.22f, 0.27f, 1f));

        DealerUi.CreateText(transform, "Title", new Vector3(0f, 1.02f, -0.3f), new Vector2(4.6f, 0.5f), 2.5f,
            $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.AlertWindowTitle")}</b>");
        _messageText = DealerUi.CreateText(transform, "Message", new Vector3(0f, 0.35f, -0.3f), new Vector2(4.3f, 0.5f), 2.5f, string.Empty);
        _messageText.enableWordWrapping = false;
        DealerUi.CreateText(transform, "Info", new Vector3(-0.4f, -0.22f, -0.3f), new Vector2(3.6f, 0.4f), 1.6f,
            MiraLocaleManager.Get("TownOfUsMira.Role.AlertWindowInfo"));
        _countText = DealerUi.CreateText(transform, "Count", new Vector3(1.95f, -0.22f, -0.3f), new Vector2(0.9f, 0.4f), 1.6f, string.Empty);

        CreateButton("Send", new Vector3(-1.15f, -0.9f, -0.3f), new Vector2(2f, 0.55f), new Color(0.15f, 0.5f, 0.2f, 1f), Send);
        CreateButton("Cancel", new Vector3(1.15f, -0.9f, -0.3f), new Vector2(2f, 0.55f), new Color(0.55f, 0.15f, 0.15f, 1f), Close);
        DealerUi.CreateText(transform, "SendText", new Vector3(-1.15f, -0.9f, -0.4f), new Vector2(1.9f, 0.45f), 2f,
            MiraLocaleManager.Get("TownOfUsMira.Role.AlertWindowSend"));
        DealerUi.CreateText(transform, "CancelText", new Vector3(1.15f, -0.9f, -0.4f), new Vector2(1.9f, 0.45f), 2f,
            MiraLocaleManager.Get("TownOfUsMira.Role.AlertWindowCancel"));
        Refresh();
    }

    [HideFromIl2Cpp]
    private void CreateButton(string buttonName, Vector3 position, Vector2 size, Color color, Action onClick)
    {
        var box = CreateBox(buttonName, position, size, color);

        // The box is scaled, so the collider is one unit wide. The button looks for it when it starts.
        box.AddComponent<BoxCollider2D>().size = Vector2.one;
        var button = box.AddComponent<PassiveButton>();
        button.OnMouseOver = new UnityEvent();
        button.OnMouseOut = new UnityEvent();
        button.OnClick.AddListener((UnityAction)onClick);
    }

    [HideFromIl2Cpp]
    private GameObject CreateBox(string boxName, Vector3 position, Vector2 size, Color color)
    {
        var box = DealerUi.CreateRenderer(transform, boxName, position, DealerUi.GetWhite(), color).gameObject;
        box.transform.localScale = new Vector3(size.x, size.y, 1f);
        return box;
    }

    [HideFromIl2Cpp]
    private void Refresh()
    {
        // The caret keeps its width while it is hidden, so the text does not move.
        var caret = Time.time % 1f < 0.5f ? "|" : "<color=#00000000>|</color>";
        _messageText.text = _message + caret;

        var limit = (int)OptionGroupSingleton<AlertOptions>.Instance.MaxCharacters;
        _countText.text = $"{_message.Length}/{limit}";
        _countText.color = _message.Length >= limit ? Color.red : Color.white;
    }
}
