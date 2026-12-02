using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TMPro;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace TownOfUs.Modules;

/// <summary>
/// Meeting mini-map for the Photographer: a meeting button opens the vanilla map and draws the subjects of the
/// selected photo as coloured dots. Clicking the button again cycles to the next photo and finally closes the map.
/// </summary>
[HarmonyPatch]
public static class PhotographerMapOverlay
{
    private static readonly List<GameObject> Dots = [];
    private static GameObject? _button;
    private static TextMeshPro? _label;
    private static int _index = -1;

    public static void Clear()
    {
        DestroyDots();
        _index = -1;
        if (_button != null)
        {
            _button.DeepDestroy();
        }

        _button = null;
        _label = null;
    }

    private static void DestroyDots()
    {
        foreach (var dot in Dots.Where(x => x != null))
        {
            dot.DeepDestroy();
        }

        Dots.Clear();
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix(MeetingHud __instance)
    {
        Clear();

        if (PlayerControl.LocalPlayer.Data.Role is not PhotographerRole role || role.Photos.Count == 0 ||
            !OptionGroupSingleton<PhotographerOptions>.Instance.ShowMiniMap)
        {
            return;
        }

        var voteArea = __instance.playerStates.FirstOrDefault(x => x.PlayerId == PlayerControl.LocalPlayer.PlayerId)
                       ?? __instance.playerStates.FirstOrDefault();
        var buttons = voteArea?.Buttons;
        var template = buttons != null && buttons.transform.childCount > 0
            ? buttons.transform.GetChild(0).gameObject
            : null;
        if (template == null || template.GetComponent<PassiveButton>() == null)
        {
            return;
        }

        _button = Object.Instantiate(template, __instance.transform);
        _button.name = "PhotographerMapButton";
        _button.layer = 5;
        _button.transform.localPosition = new Vector3(3.6f, 2.2f, -3f);
        _button.transform.localScale *= 1.1f;
        _button.SetActive(true);

        var passive = _button.GetComponent<PassiveButton>();
        passive.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        passive.OnClick.AddListener((UnityAction)OnButtonClick);

        var text = Object.Instantiate(__instance.MeetingAbilityButton.buttonLabelText.gameObject, _button.transform);
        text.transform.localPosition = new Vector3(0, -0.2f, 0f);
        _label = text.GetComponent<TextMeshPro>();
        _label.color = Color.white;
        _label.fontSize = 2.5f;
        _label.fontSizeMax = 2.5f;
        _label.fontSizeMin = 2.5f;
        _label.m_enableWordWrapping = false;
        UpdateLabel(role.Photos.Count);
    }

    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Close))]
    [HarmonyPostfix]
    public static void MapClosePostfix()
    {
        DestroyDots();
        _index = -1;
        if (_label != null && PlayerControl.LocalPlayer.Data.Role is PhotographerRole role)
        {
            UpdateLabel(role.Photos.Count);
        }
    }

    private static void UpdateLabel(int count)
    {
        if (_label != null)
        {
            _label.text = $"{MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerMapButton")} {Math.Max(_index + 1, 0)}/{count}";
        }
    }

    private static void OnButtonClick()
    {
        if (PlayerControl.LocalPlayer.Data.Role is not PhotographerRole role || role.Photos.Count == 0 || !MeetingHud.Instance)
        {
            return;
        }

        var mapOpen = MapBehaviour.Instance != null && MapBehaviour.Instance.gameObject.activeSelf;
        if (mapOpen && _index >= role.Photos.Count - 1)
        {
            MapBehaviour.Instance!.Close();
            return;
        }

        if (!mapOpen)
        {
            HudManager.Instance.InitMap();
            MapBehaviour.Instance?.ShowNormalMap();
            _index = -1;
        }

        _index++;
        Show(role.Photos[_index]);
        UpdateLabel(role.Photos.Count);
    }

    private static Color GetColor(PhotoSubject subject)
    {
        var colors = Palette.PlayerColors;
        if (subject.DisplayedColorId >= 0 && subject.DisplayedColorId < colors.Length)
        {
            return colors[subject.DisplayedColorId];
        }

        return subject.ExactColor ?? Color.grey;
    }

    private static void Show(PhotographerPhoto photo)
    {
        DestroyDots();
        var map = MapBehaviour.Instance;
        if (map == null || !ShipStatus.Instance)
        {
            return;
        }

        foreach (var subject in photo.Subjects)
        {
            var dot = Object.Instantiate(map.HerePoint.gameObject, map.HerePoint.transform.parent);
            dot.name = $"Photographer Photo {subject.PlayerId} Map Icon";
            var renderer = dot.GetComponent<SpriteRenderer>();
            renderer.enabled = true;

            if (subject.IsBody)
            {
                renderer.sprite = TouAssets.MapBodySprite;
                renderer.color = GetColor(subject);
            }
            else if (subject.DisplayedColorId >= 0)
            {
                PlayerMaterial.SetColors(subject.DisplayedColorId, renderer);
            }
            else
            {
                PlayerMaterial.SetColors(subject.ExactColor ?? Color.grey, renderer);
            }

            var location = (Vector3)(subject.Position / ShipStatus.Instance.MapScale);
            location.x *= Mathf.Sign(ShipStatus.Instance.transform.localScale.x);
            location.z = -1.99f;
            dot.transform.localPosition = location;
            dot.transform.localScale = Vector3.one;
            Dots.Add(dot);
        }
    }
}
