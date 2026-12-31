using AmongUs.Data;
using InnerNet;
using Reactor.Utilities.Attributes;
using UnityEngine;

namespace TownOfUs.Networking.LobbyCodes;

// The normal code field can submit as soon as the sixth character is typed.
// Default to explicit submission so longer aliases can be typed in full.
[RegisterInIl2Cpp]
public sealed class LobbyCodeEntry(IntPtr cppPtr) : MonoBehaviour(cppPtr)
{
    private sealed record Preview(string Alias, string Code, int GameId)
    {
        public bool Confirmed { get; set; }
        public bool Edited { get; set; }
    }

    private EnterCodeManager _menu = null!;
    private LobbyAlias? _pending;
    private Preview? _preview;
    private string _message = string.Empty;
    private int _limit;
    private bool _initialized;
    private bool _wasModdedEu;
    private bool _autoSubmit;
    private bool _hidden;
    private bool _autoSize;
    private float _minSize;
    private GUIStyle? _button;
    private GUIStyle? _label;

    internal static bool Active { get; private set; }

    private void OnEnable()
    {
        _menu = GetComponent<EnterCodeManager>();
        _wasModdedEu = false;
        _initialized = false;
    }

    private void OnDisable()
    {
        if (Active) Restore();
        ClearPreview(true);
    }

    private bool CheckRegion()
    {
        var eu = LobbyCodeHost.IsModdedEu;
        if (_wasModdedEu && !eu)
        {
            if (Active) Restore();
            ClearPreview(true);
            _initialized = false;
            _wasModdedEu = false;
            return false;
        }
        _wasModdedEu = eu;
        return true;
    }

    private void ClearPreview(bool clearCode)
    {
        if (_preview == null) return;
        var code = _preview.Code;
        _preview = null;
        if (!_menu || !_menu.enterCodeField) return;
        var field = _menu.enterCodeField;
        if (clearCode && (field.text == code || (field.Hidden && !_hidden)))
        {
            field.SetText(string.Empty);
            if (_menu.isActiveAndEnabled) _menu.SetGameFields(false);
        }
        SetHidden(field, _hidden);
    }

    private void OnCodeEdited()
    {
        // Backspacing part of the code must not reveal the remaining letters on stream.
        if (_preview != null && _menu && _menu.enterCodeField &&
            !string.IsNullOrEmpty(_menu.enterCodeField.text) && DataManager.Settings.Gameplay.StreamerMode)
        {
            _preview.Edited = true;
            _preview.Confirmed = false;
            return;
        }
        ClearPreview(false);
    }

    private static void SetHidden(TextBoxTMP field, bool hidden)
    {
        if (field.Hidden == hidden) return;
        // Redrawing a full six-letter code must not trigger another lookup.
        var autoSubmit = field.SendOnFullChars;
        try
        {
            field.SendOnFullChars = false;
            field.Hidden = hidden;
            field.SetText(field.text);
        }
        finally
        {
            field.SendOnFullChars = autoSubmit;
        }
    }

    // The directory resolves the alias first. Show it only once the game confirms the same room.
    internal void ConfirmPreview(int gameId)
    {
        if (_preview == null || !CheckRegion() || _preview.Edited) return;
        if (!_menu || !_menu.isActiveAndEnabled || !_menu.enterCodeField || _menu.enterCodeField.text != _preview.Code)
        {
            OnCodeEdited();
            return;
        }

        // A failed lookup still leaves the native code in the field. Keep masking it.
        _preview.Confirmed = _preview.GameId == gameId;
    }

    private void Update()
    {
        if (!_menu || !_menu.isActiveAndEnabled || !CheckRegion()) return;
        var field = _menu.enterCodeField;
        if (!_initialized && field)
        {
            _initialized = true;
            if (!Active) Toggle();
        }
        if (_preview != null && (!field || _preview.Edited || field.text != _preview.Code)) OnCodeEdited();
        if ((Active || _preview != null) && field)
        {
            SetHidden(field, _hidden || DataManager.Settings.Gameplay.StreamerMode);
        }

        if (Input.GetKeyDown(KeyCode.F2))
        {
            Toggle();
        }
        else if (Active && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            Search();
        }
    }

    private void Toggle()
    {
        if (Active)
        {
            Restore();
            return;
        }

        var field = _menu.enterCodeField;
        if (!field) return;
        if (_preview == null) _hidden = field.Hidden;
        _preview = null;
        Active = true;
        _limit = field.characterLimit;
        _autoSubmit = field.SendOnFullChars;
        _autoSize = field.outputText.enableAutoSizing;
        _minSize = field.outputText.fontSizeMin;
        field.SendOnFullChars = false;
        field.Hidden = _hidden || DataManager.Settings.Gameplay.StreamerMode;
        field.characterLimit = LobbyAlias.MaxLength;
        field.outputText.enableAutoSizing = true;
        field.outputText.fontSizeMin = _minSize * 0.5f;
        field.SetText(string.Empty);
        _menu.SetGameFields(false);
        field.GiveFocus();
        _message = MiraLocaleManager.Get("LilWindCodeFormat");
    }

    private void Restore(string code = "")
    {
        _pending = null;
        try
        {
            if (!_menu || !_menu.enterCodeField) return;
            var field = _menu.enterCodeField;
            field.characterLimit = _limit;
            field.Hidden = _hidden || (code.Length > 0 && DataManager.Settings.Gameplay.StreamerMode);
            field.outputText.enableAutoSizing = _autoSize;
            field.outputText.fontSizeMin = _minSize;
            field.SetText(code);
            field.SendOnFullChars = _autoSubmit;
        }
        finally
        {
            Active = false;
        }
    }

    private void Search()
    {
        if (_pending != null) return;
        if (!CheckRegion()) return;

        var alias = LobbyAlias.Parse(_menu.enterCodeField.text);
        if (alias == null)
        {
            _message = MiraLocaleManager.Get("LilWindCodeFormat");
            _menu.enterCodeField.GiveFocus();
            return;
        }

        _pending = alias;
        _message = MiraLocaleManager.Get("LilWindCodeSearching");
        SteamLobbyDirectory.Find(alias, (status, gameId) =>
        {
            if (!this || !Active || _pending != alias || !_menu || !_menu.isActiveAndEnabled) return;
            _pending = null;
            if (!CheckRegion()) return;

            var field = _menu.enterCodeField;
            if (!alias.Name.Equals(field.text?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                _message = MiraLocaleManager.Get("LilWindCodeFormat");
                return;
            }

            if (status == LookupStatus.Found)
            {
                var code = GameCode.IntToGameName(gameId);
                if (code is { Length: 6 } && GameCode.GameNameToInt(code) == gameId)
                {
                    // RegionInstall can select a different region at startup. Only switch
                    // after resolving a valid alias, leaving regular joins untouched.
                    if (!LobbyCodeHost.IsModdedEu)
                    {
                        var region = ServerManager.InstanceExists
                            ? ServerManager.Instance.AvailableRegions?.FirstOrDefault(r =>
                                r != null && LobbyAlias.IsModdedEu(r.PingServer))
                            : null;
                        if (region != null) ServerManager.Instance.SetRegion(region);
                        if (!LobbyCodeHost.IsModdedEu)
                        {
                            _message = MiraLocaleManager.Get("LilWindCodeRegionMissing");
                            return;
                        }
                        _wasModdedEu = true;
                    }
                    // Let the game show the host, permissions and capacity before joining.
                    Restore(code);
                    _preview = new Preview(alias.Name, code, gameId);
                    _menu.LookForGame();
                    return;
                }
            }

            _message = MiraLocaleManager.Get(status switch
            {
                LookupStatus.Missing => "LilWindCodeMissing",
                LookupStatus.Conflict => "LilWindCodeConflict",
                _ => "LilWindCodeOffline"
            });
        });
    }

    private void OnGUI()
    {
        if (!_menu || !_menu.isActiveAndEnabled) return;
        _button ??= new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        _label ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        _button.fontSize = _label.fontSize = Mathf.RoundToInt(17f * scale);
        float center = Screen.width * 0.5f;
        float y = Screen.height - 60f * scale;
        string? caption = Active ? _message : null;
        if (_preview is { Confirmed: true } preview && !DataManager.Settings.Gameplay.StreamerMode)
        {
            caption = MiraLocaleManager.Get("LilWindCodePreview").Replace("<code>", preview.Alias);
        }
        if (caption != null)
        {
            GUI.Box(new Rect(center - 310f * scale, y - 38f * scale, 620f * scale, 34f * scale), caption, _label);
        }

        if (Active && GUI.Button(new Rect(center + 4f * scale, y, 220f * scale, 40f * scale),
                MiraLocaleManager.Get("LilWindCodeSearch"), _button))
        {
            Search();
        }

        var toggle = MiraLocaleManager.Get(Active ? "LilWindCodeNormal" : "LilWindCodeCustom");
        if (GUI.Button(new Rect(center - (Active ? 224f : 110f) * scale, y, 220f * scale, 40f * scale),
                toggle, _button)) Toggle();
    }
}
