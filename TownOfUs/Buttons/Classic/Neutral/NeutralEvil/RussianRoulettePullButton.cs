using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class RussianRoulettePullButton : TownOfUsRoleButton<RussianRouletteRole, PlayerControl>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.RussianRoulettePull", "Pull Trigger");
    public override BaseKeybind Keybind => Keybinds.PrimaryAction;
    public override Color TextOutlineColor => TownOfUsColors.RussianRoulette;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<RussianRouletteOptions>.Instance.PullCooldown + MapCooldown, 5f, 120f);
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyVanillaAssets.KillSprite : TouCrewAssets.SheriffShootSprite;

    private bool _animating;

    /// <summary>
    /// Unlocks the button, in case an animation of an earlier round never reported back.
    /// </summary>
    public void ResetAnimation()
    {
        _animating = false;
    }

    public override bool CanUse()
    {
        return !_animating && base.CanUse();
    }

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance);
    }

    protected override void OnClick()
    {
        if (Target == null || Role == null)
        {
            Error("Russian Roulette Pull: Target or Role is null");
            return;
        }

        // The owner rolls the outcome now, and the target (range check) is captured at click time.
        var outcome = RouletteOdds.Roll(Role.PullsSurvived + 1);
        var target = Target;

        if (!OptionGroupSingleton<RussianRouletteOptions>.Instance.ShowCylinderAnimation)
        {
            ApplyOutcome(target, outcome);
            return;
        }

        // Only the owner sees the cylinder. The button stays locked until it stops (or a meeting discards it).
        _animating = true;
        RouletteCylinderOverlay.Play(RouletteOdds.KillBullets(Role.PullsSurvived + 1), outcome,
            () =>
            {
                _animating = false;
                ApplyOutcome(target, outcome);
                ResetCooldownAndOrEffect();
            },
            () => _animating = false);
    }

    /// <summary>
    /// Applies a pre-rolled outcome. Discarded, and not counted, when a meeting is running or the role is gone.
    /// </summary>
    public void ApplyOutcome(PlayerControl target, RouletteOutcome outcome)
    {
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance || ExileController.Instance || local == null || !local || local.HasDied() ||
            Role == null)
        {
            return;
        }

        RussianRouletteRole.RpcRecordPull(local, (byte)outcome);

        switch (outcome)
        {
            case RouletteOutcome.KillTarget:
                if (target != null && target && !target.HasDied())
                {
                    // Shields, Fairy, Cleric, Veteran alert etc. are handled by the murder pipeline.
                    local.RpcCustomMurder(target, MeetingCheck.OutsideMeeting);
                }

                break;

            case RouletteOutcome.Suicide:
                // The Russian Roulette is the killer of record, so the target is never framed.
                local.RpcCustomMurder(local, MeetingCheck.OutsideMeeting);
                Coroutines.Start(MiscUtils.CoFlash(Color.red));
                break;

            default:
                var notif = Helpers.CreateAndShowNotification(
                    $"<b>{TownOfUsColors.RussianRoulette.ToTextColor()}{MiraLocaleManager.Get("TownOfUsMira.Role.RussianRouletteBlank")}</color></b>",
                    Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Sheriff);
                notif.AdjustNotification();

                if (target != null && target)
                {
                    RussianRouletteRole.RpcRouletteBlankNotify(local, target);
                }

                break;
        }
    }
}
