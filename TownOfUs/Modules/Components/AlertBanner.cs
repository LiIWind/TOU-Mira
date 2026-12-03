using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.Extensions;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Modules.Components;

/// <summary>
/// The Alert's message at the top of everyone's screen.
/// </summary>
[RegisterInIl2Cpp]
public sealed class AlertBanner(IntPtr cppPtr) : MonoBehaviour(cppPtr)
{
    private const float IntroSeconds = 0.35f;

    private static AlertBanner _active;

    private float _elapsed;
    private float _duration;

    [HideFromIl2Cpp]
    public static void Show(string message)
    {
        if (_active)
        {
            _active.gameObject.Destroy();
        }

        // In front of tasks, so nobody misses it.
        var root = new GameObject("AlertBanner") { layer = DealerUi.UiLayer };
        root.transform.SetParent(HudManager.Instance.transform, false);
        root.transform.localPosition = new Vector3(0f, 2.3f, -70f);

        _active = root.AddComponent<AlertBanner>();
        _active._duration = OptionGroupSingleton<AlertOptions>.Instance.AlertDuration;
        _active.Build(message);

        TouAudio.PlaySound(TouAudio.TrackerActivateSound);
    }

    public void Update()
    {
        _elapsed += Time.deltaTime;
        if (_elapsed >= _duration)
        {
            gameObject.Destroy();
            return;
        }

        var scale = DealerUi.EaseOutBack(_elapsed / IntroSeconds);
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    [HideFromIl2Cpp]
    private void Build(string message)
    {
        DealerUi.CreateRenderer(transform, "Border", Vector3.zero, DealerUi.GetWhite(), TownOfUsColors.Alert)
            .transform.localScale = new Vector3(4.7f, 0.9f, 1f);
        DealerUi.CreateRenderer(transform, "Background", new Vector3(0f, 0f, -0.1f), DealerUi.GetWhite(), new Color(0.1f, 0.1f, 0.13f, 1f))
            .transform.localScale = new Vector3(4.6f, 0.8f, 1f);

        DealerUi.CreateText(transform, "Title", new Vector3(0f, 0.24f, -0.2f), new Vector2(4.4f, 0.25f), 1.5f,
            $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.AlertBannerTitle")}</b>").color = TownOfUsColors.Alert;
        DealerUi.CreateText(transform, "Message", new Vector3(0f, -0.1f, -0.2f), new Vector2(4.4f, 0.5f), 3f, $"<b>{message}</b>")
            .enableWordWrapping = false;

        transform.localScale = Vector3.zero;
    }
}
