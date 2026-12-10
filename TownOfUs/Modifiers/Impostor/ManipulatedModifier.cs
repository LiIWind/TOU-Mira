using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Networking;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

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
    // Only once the victim knows: before that nothing may give the manipulation away.
    public override bool CanReport => !KillPhase;

    /// <summary>True once the delay is over: the player now has to kill.</summary>
    public bool KillPhase => Duration - TimeRemaining >= OptionGroupSingleton<ManipulatorOptions>.Instance.ManipulateDelay;

    private bool _announced;

    public override string GetDescription()
    {
        return MiraLocaleManager.Get("TownOfUsMira.Role.ManipulatedCountdown")
            .Replace("<seconds>", $"{Mathf.CeilToInt(Mathf.Max(TimeRemaining, 0f))}");
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();

        if (!Player.AmOwner || _announced || !KillPhase)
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
        ClearManipulatorTarget();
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
