using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TMPro;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TownOfUs.Modifiers.Impostor;

/// <summary>
/// Added on every client by <see cref="ManipulatorRole.RpcManipulate"/>; each client runs its own timer.
/// After the delay the player must kill someone; when time runs out, their own client kills them.
/// </summary>
public sealed class ManipulatedModifier(byte manipulatorId) : DisabledModifier
{
    public byte ManipulatorId { get; } = manipulatorId;

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.Manipulated", "Manipulated");

    public override float Duration => OptionGroupSingleton<ManipulatorOptions>.Instance.ManipulateDelay +
                                      OptionGroupSingleton<ManipulatorOptions>.Instance.KillTime;

    public override bool AutoStart => true;
    public override bool HideOnUi => !KillPhase;
    public override bool CanUseAbilities => true;
    public override bool CanUseConsoles => true;
    public override bool CanOpenMap => true;
    // From the moment of infection: no reporting bodies (the emergency button is blocked in ManipulatorEvents).
    // Doors, tasks and other consoles stay usable.
    public override bool CanReport => false;

    /// <summary>True once the delay is over: the player now has to kill.</summary>
    public bool KillPhase => Duration - TimeRemaining >= OptionGroupSingleton<ManipulatorOptions>.Instance.ManipulateDelay;

    private bool _announced;

    // On-screen countdown for the victim only, built from the Scatter timer prefab.
    private GameObject? _timerUi;
    private TextMeshProUGUI? _timerText;
    private Image? _timerBar;
    private float _tickTimer = 1f;

    public override string GetDescription()
    {
        return MiraLocaleManager.Get("TownOfUsMira.Role.ManipulatedCountdown")
            .Replace("<seconds>", $"{Mathf.CeilToInt(Mathf.Max(TimeRemaining, 0f))}");
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();

        if (!Player.AmOwner)
        {
            return;
        }

        UpdateTimerUi();

        if (_announced || !KillPhase)
        {
            return;
        }

        _announced = true;
        TouAudio.PlaySound(LilWindAssets.ManipulatedAlarmSound);
        Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.Impostor, alpha: 0.4f));
        var notif = Helpers.CreateAndShowNotification(
            $"<b>{TownOfUsColors.Impostor.ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.ManipulatedNotif")}</color></b>",
            Color.white, new Vector3(0f, 1f, -20f), spr: LilWindAssets.ManipulatorIcon);
        notif.AdjustNotification();
    }

    public override void OnTimerComplete()
    {
        // Only the victim's own client sends the death; a meeting in progress saves them.
        if (!Player.AmOwner || Player.HasDied() || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        Player.RpcSpecialMultiMurder([Player], MeetingCheck.OutsideMeeting, true, ignoreShields: true,
            resetKillTimer: false, teleportMurderer: false, showKillAnim: false, causeOfDeath: "Manipulated");
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }

    public override void OnDeactivate()
    {
        base.OnDeactivate();
        DestroyTimerUi();
        ClearManipulatorTarget();
    }

    private void UpdateTimerUi()
    {
        if (!KillPhase || Player.HasDied() || MeetingHud.Instance || ExileController.Instance)
        {
            if (_timerUi)
            {
                _timerUi!.SetActive(false);
            }

            _tickTimer = 1f;
            return;
        }

        if (!_timerUi && !CreateTimerUi())
        {
            return;
        }

        var killTime = OptionGroupSingleton<ManipulatorOptions>.Instance.KillTime;
        var remaining = Mathf.Max(TimeRemaining, 0f);
        var seconds = Mathf.CeilToInt(remaining);
        var color = seconds switch
        {
            > 10 => Color.yellow,
            > 5 => new Color(1f, 0.5f, 0f),
            _ => Color.red
        };

        _timerText!.text = MiraLocaleManager.Get("TownOfUsMira.Role.ManipulatedCountdown")
            .Replace("<seconds>", $"{color.ToTextColor()}{seconds}s</color>");
        _timerBar!.fillAmount = killTime > 0f ? Mathf.Clamp01(remaining / killTime) : 0f;
        _timerBar.color = color;
        _timerUi!.SetActive(true);

        // Ticking in the last 10 seconds, faster pitch as time runs out.
        if (seconds > 10)
        {
            _tickTimer = 1f;
            return;
        }

        _tickTimer -= Time.fixedDeltaTime;
        if (_tickTimer <= 0f)
        {
            _tickTimer = 1f;
            SoundManager.Instance.PlaySoundImmediate(
                GameManagerCreator.Instance.HideAndSeekManagerPrefab.FinalHideCountdownSFX, false, 1f,
                1.5f - seconds / 20f, SoundManager.Instance.SfxChannel);
        }
    }

    private bool CreateTimerUi()
    {
        if (!HudManager.Instance)
        {
            return false;
        }

        _timerUi = Object.Instantiate(TouAssets.ScatterUI.LoadAsset(), HudManager.Instance.transform);
        // Below the Scatter timer so both fit when a player has both.
        _timerUi.transform.localPosition = new Vector3(-3.22f, 1.66f, -10f);

        var canvas = _timerUi.transform.FindChild("ScatterCanvas");
        _timerText = canvas.FindChild("ScatterText").gameObject.GetComponent<TextMeshProUGUI>();
        _timerText.gameObject.SetActive(true);
        _timerBar = canvas.FindChild("ScatterBar").gameObject.GetComponent<Image>();
        canvas.FindChild("ScatterIcon").gameObject.GetComponent<Image>().sprite = LilWindAssets.ManipulatorIcon.LoadAsset();
        return true;
    }

    private void DestroyTimerUi()
    {
        if (_timerUi)
        {
            _timerUi!.Destroy();
        }

        _timerUi = null;
        _timerText = null;
        _timerBar = null;
    }

    private void ClearManipulatorTarget()
    {
        var manipulator = MiscUtils.PlayerById(ManipulatorId);
        if (manipulator && manipulator!.Data && manipulator.Data.Role is ManipulatorRole role &&
            role.ActiveTargetId == Player.PlayerId)
        {
            role.ActiveTargetId = ManipulatorRole.NoTarget;
        }
    }
}
