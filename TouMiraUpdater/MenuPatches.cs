using HarmonyLib;
using TMPro;
using Twitch;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TouMiraUpdater;

/// <summary>
/// A button in the main menu that opens the list of versions. The newest one is at the top.
/// </summary>
[HarmonyPatch(typeof(MainMenuManager))]
internal static class MenuPatches
{
    private const int MaxEntries = 6;
    private const string UpdateColor = "#FFD24D";
    private const string InstalledColor = "#5CE07A";

    private static readonly List<(PassiveButton Button, TextMeshPro Text, ModRelease Release)> Entries = [];

    private static PassiveButton? _mainButton;
    private static TextMeshPro? _mainText;
    private static bool _open;
    private static bool _built;
    private static Task? _reportedInstall;

    [HarmonyPatch(nameof(MainMenuManager.Start))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void StartPostfix(MainMenuManager __instance)
    {
        Entries.Clear();
        _open = false;
        _built = false;
        _reportedInstall = Updater.Install;

        try
        {
            _mainButton = CreateButton(__instance, "TouMiraVersionsButton", new Vector2(0.815f, 0.52f), true, out _mainText);
            _mainButton.OnClick.AddListener((Action)ToggleList);
        }
        catch (Exception e)
        {
            _mainButton = null;
            UpdaterPlugin.Logger.LogError($"Could not add the versions button: {e}");
        }
    }

    [HarmonyPatch(nameof(MainMenuManager.LateUpdate))]
    [HarmonyPostfix]
    public static void LateUpdatePostfix(MainMenuManager __instance)
    {
        if (!_mainButton || _mainText == null)
        {
            return;
        }

        var releases = Updater.Releases is { IsCompletedSuccessfully: true } task ? task.Result : null;
        if (!_built && releases != null)
        {
            _built = true;
            // A column next to the button, growing upwards, with the newest version at the top.
            var count = Math.Min(releases.Count, MaxEntries);
            for (var i = 0; i < count; i++)
            {
                var release = releases[i];
                var button = CreateButton(__instance, $"TouMiraVersion{i}", new Vector2(1.05f, 0.52f + (count - 1 - i) * 0.085f), false, out var text);
                button.OnClick.AddListener((Action)(() => Choose(release)));
                button.gameObject.SetActive(_open);
                Entries.Add((button, text, release));
            }
        }

        var installing = Updater.Install is { IsCompleted: false };
        var outdated = releases is { Count: > 0 } && !Updater.IsInstalled(releases[0]);
        var mainLabel = outdated ? $"<color={UpdateColor}>Aktualizuj!</color>" : "Wersje moda";
        SetText(_mainText, installing ? "Pobieranie..." : mainLabel);

        for (var i = 0; i < Entries.Count; i++)
        {
            var (_, text, release) = Entries[i];
            // Green: installed. Gold: the newest, not installed yet.
            var label = release.Tag;
            if (Updater.IsInstalled(release))
            {
                label = $"<color={InstalledColor}>{label}{(Updater.PendingTag != null ? " (po restarcie)" : string.Empty)}</color>";
            }
            else if (i == 0)
            {
                label = $"<color={UpdateColor}>{label}</color>";
            }

            SetText(text, label);
        }

        if (Updater.Install is { IsCompleted: true } install && install != _reportedInstall)
        {
            _reportedInstall = install;
            ShowPopup(install.IsCompletedSuccessfully
                ? $"Zainstalowano {Updater.PendingTag}.\nUruchom grę ponownie, żeby zmiany zadziałały.\nWszyscy w lobby muszą mieć tę samą wersję."
                : $"Nie udało się zmienić wersji:\n{install.Exception?.GetBaseException().Message}");
        }
    }

    private static void ToggleList()
    {
        if (Updater.Releases is { IsFaulted: true } failed)
        {
            ShowPopup($"Nie udało się pobrać listy wersji z GitHuba:\n{failed.Exception?.GetBaseException().Message}");
            return;
        }

        if (Updater.Releases is not { IsCompletedSuccessfully: true })
        {
            ShowPopup("Lista wersji jeszcze się wczytuje. Spróbuj za chwilę.");
            return;
        }

        if (Entries.Count == 0)
        {
            ShowPopup("Na GitHubie nie ma jeszcze żadnej wersji moda.");
            return;
        }

        _open = !_open;
        foreach (var (button, _, _) in Entries)
        {
            button.gameObject.SetActive(_open);
        }
    }

    private static void Choose(ModRelease release)
    {
        if (Updater.Install is { IsCompleted: false } || Updater.IsInstalled(release))
        {
            return;
        }

        Updater.StartInstall(release);
    }

    private static string WithoutPolishLetters(string text)
    {
        const string polish = "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ";
        const string plain = "acelnoszzACELNOSZZ";
        return new string(text.Select(x => polish.IndexOf(x) is var i and >= 0 ? plain[i] : x).ToArray());
    }

    private static void SetText(TextMeshPro text, string value)
    {
        if (text.text != value)
        {
            text.text = value;
        }
    }

    private static void ShowPopup(string text)
    {
        var popup = Object.Instantiate(DestroyableSingleton<TwitchManager>.Instance.TwitchPopup);
        popup.TextAreaTMP.enableAutoSizing = true;

        // The fonts of the menu have no Polish letters.
        popup.Show(WithoutPolishLetters(text));
    }

    /// <summary>
    /// A copy of a button of the menu. Town of Us has its own style, so its button is used when it is there.
    /// </summary>
    private static PassiveButton CreateButton(MainMenuManager menu, string name, Vector2 anchor, bool keepIcon, out TextMeshPro text)
    {
        var template = GameObject.Find("GithubCodeButton")?.GetComponent<PassiveButton>() ?? menu.newsButton;
        var button = Object.Instantiate(template, template.transform.parent);
        button.name = name;

        var position = button.GetComponent<AspectPosition>() ?? button.gameObject.AddComponent<AspectPosition>();
        position.Alignment = AspectPosition.EdgeAlignments.Center;
        position.anchorPoint = anchor;
        position.updateAlways = true;

        // The translators would put their own text back.
        foreach (var component in button.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component.GetIl2CppType().Name is "TmpMiraTranslator" or "TextTranslatorTMP" or "NewsCountButton")
            {
                Object.DestroyImmediate(component);
            }
        }

        // Everything after the text and the two backgrounds, like the counter of the news button.
        for (var i = button.transform.childCount - 1; i > 2; i--)
        {
            Object.DestroyImmediate(button.transform.GetChild(i).gameObject);
        }

        if (!keepIcon && button.transform.childCount > 2)
        {
            foreach (var index in new[] { 1, 2 })
            {
                var part = button.transform.GetChild(index);
                if (part.childCount > 0)
                {
                    part.GetChild(0).gameObject.SetActive(false);
                }
            }
        }

        text = button.GetComponentInChildren<TextMeshPro>(true);
        text.enableAutoSizing = true;
        text.fontSizeMin = 1.5f;
        text.fontSizeMax = 3f;
        text.enableWordWrapping = false;
        text.text = string.Empty;

        button.OnClick = new Button.ButtonClickedEvent();
        return button;
    }
}
