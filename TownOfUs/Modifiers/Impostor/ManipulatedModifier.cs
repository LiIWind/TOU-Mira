using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TMPro;
using TownOfUs.Buttons.Impostor;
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
    private const float ConfirmationTimeout = 5f;

    public byte ManipulatorId { get; } = manipulatorId;

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.Manipulated", "Manipulated");

    public override float Duration => OptionGroupSingleton<ManipulatorOptions>.Instance.ManipulateDelay +
                                      OptionGroupSingleton<ManipulatorOptions>.Instance.KillTime;

    public override bool AutoStart => true;
    public override bool HideOnUi => !KillPhase;
    public override bool CanUseAbilities => !_pendingTarget;
    public override bool CanUseConsoles => true;
    public override bool CanOpenMap => true;
    // From the moment of infection: no reporting bodies (the emergency button is blocked in ManipulatorEvents).
    // Doors, tasks and other consoles stay usable.
    public override bool CanReport => false;

    public bool KillPhase => TimerActive && TimeRemaining <= OptionGroupSingleton<ManipulatorOptions>.Instance.KillTime;
    internal bool CanAttack => KillPhase && TimeRemaining > 0f && !_pendingTarget;

    private readonly HashSet<byte> _attemptedTargets = [];
    private PlayerControl? _pendingTarget;
    private float _confirmUntil;
    private bool _released;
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

    internal bool TryBeginAttack(PlayerControl target)
    {
        if (!CanAttack)
        {
            return false;
        }

        // Reserve before sending: on the host the result can arrive inside RpcCustomMurder.
        _pendingTarget = target;
        _confirmUntil = Time.time + ConfirmationTimeout;
        ObserveAttack(target);
        return true;
    }

    internal void ObserveAttack(PlayerControl target) => _attemptedTargets.Add(target.PlayerId);

    internal void ResolveAttack(PlayerControl target, bool killed)
    {
        if (killed)
        {
            ReleaseAfterKill(target);
            return;
        }

        if (_pendingTarget == target)
        {
            _pendingTarget = null;
        }
    }

    internal void ReleaseAfterKill(PlayerControl target, bool afterAnimation = false)
    {
        if (target == Player || (afterAnimation && !_attemptedTargets.Contains(target.PlayerId)))
        {
            return;
        }

        Release();
    }

    private void Release()
    {
        if (_released)
        {
            return;
        }

        // RemoveSelf only queues removal for the next physics tick.
        _released = true;
        _pendingTarget = null;
        ResetTimer();
        RemoveSelf();
        DestroyTimerUi();
    }

    public override void FixedUpdate()
    {
        // A last-tick attack may still be in flight. Never offer another attack at zero,
        // and bound the wait in case the host leaves without replying.
        if (TimeRemaining <= 0f && _pendingTarget && Time.time < _confirmUntil)
        {
            return;
        }

        base.FixedUpdate();

        if (!Player.AmOwner || !TimerActive)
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
        if (_released || !Player.AmOwner || Player.HasDied() || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        Player.RpcSpecialMultiMurder([Player], MeetingCheck.OutsideMeeting, true, ignoreShields: true,
            resetKillTimer: false, teleportMurderer: false, showKillAnim: false, causeOfDeath: "Manipulated");
    }

    public override void OnMeetingStart()
    {
        Release();
    }

    public override void OnDeactivate()
    {
        base.OnDeactivate();
        DestroyTimerUi();
        ClearManipulatorTarget();
        if (Player.AmOwner)
        {
            CustomButtonSingleton<ManipulatedKillButton>.Instance.ResetTarget();
        }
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
        _timerUi.transform.localPosition = new Vector3(0f, 1.66f, -10f);

        // Scatter uses a left pivot and a separately offset, half-width label.
        // Center the cloned canvas and give the countdown the full width of the bar.
        var canvas = _timerUi.transform.FindChild("ScatterCanvas").GetComponent<RectTransform>();
        canvas.pivot = new Vector2(0.5f, canvas.pivot.y);
        canvas.anchoredPosition = new Vector2(0f, canvas.anchoredPosition.y);

        _timerText = canvas.FindChild("ScatterText").gameObject.GetComponent<TextMeshProUGUI>();
        var label = _timerText.rectTransform;
        label.anchoredPosition = new Vector2(0f, label.anchoredPosition.y);
        label.sizeDelta = new Vector2(canvas.rect.width / label.localScale.x, label.sizeDelta.y);
        _timerText.alignment = TextAlignmentOptions.Center;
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
