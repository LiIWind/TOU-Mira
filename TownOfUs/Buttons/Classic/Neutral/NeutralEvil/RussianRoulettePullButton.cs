using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Events;
using TownOfUs.Events.Crewmate;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Other;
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
        return !_animating && !PlayerControl.LocalPlayer.inVent && base.CanUse();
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

        // Pestilence and a Veteran on alert kill whoever pulls the trigger at them. That death needs the host,
        // so it lands after this click: the pull must not count as survived.
        if (TargetKillsShooter(Target))
        {
            return;
        }

        Pull(Target, false);
    }

    /// <summary>
    /// Pulls the trigger at a target whose protection (Cleric barrier, Warden fortify, Survivor vest) cancelled the
    /// click. Like a shot at a shielded player, it is a blank that counts; only the suicide chance stays.
    /// </summary>
    public void PullAtProtectedTarget(PlayerControl target)
    {
        if (Role == null || _animating || TargetKillsShooter(target) ||
            PlayerControl.LocalPlayer.HasModifier<RoleblockedModifier>())
        {
            return;
        }

        Pull(target, true);
        if (!_animating)
        {
            // The click was cancelled, so nothing else starts the cooldown.
            ResetCooldownAndOrEffect();
        }
    }

    private void Pull(PlayerControl target, bool protectedTarget)
    {
        // The owner rolls the outcome now, and the target (range check) is captured at click time.
        var outcome = RouletteOdds.Roll(Role!.PullsSurvived + 1);
        if (protectedTarget && outcome is RouletteOutcome.KillTarget)
        {
            outcome = RouletteOutcome.Blank;
        }

        if (!OptionGroupSingleton<RussianRouletteOptions>.Instance.ShowCylinderAnimation)
        {
            ApplyOutcome(target, outcome);
            return;
        }

        // Only the owner sees the cylinder. The button stays locked until it stops (or a meeting discards it).
        _animating = true;
        RouletteCylinderOverlay.Play(RouletteOdds.KillBullets(Role.PullsSurvived + 1), RouletteOdds.SuicideBullets(),
            outcome,
            () =>
            {
                _animating = false;
                ApplyOutcome(target, outcome);
                ResetCooldownAndOrEffect();
            },
            () => _animating = false);
    }

    /// <summary>
    /// Mirrors <see cref="InvulnerabilityEvents" /> and <see cref="VeteranEvents" />: true when the click makes the
    /// target kill the Russian Roulette.
    /// </summary>
    private static bool TargetKillsShooter(PlayerControl target)
    {
        var shooter = PlayerControl.LocalPlayer;
        if (target == shooter || shooter.HasModifier<IndirectAttackerModifier>())
        {
            return false;
        }

        if (target.HasModifier<VeteranAlertModifier>() &&
            !shooter.HasModifier<InvulnerabilityModifier>() && !shooter.HasModifier<VeteranAlertModifier>())
        {
            return true;
        }

        return target.TryGetModifier<InvulnerabilityModifier>(out var invulnerability) &&
               invulnerability.AttackAllInteractions && !shooter.HasModifier<IgnoreInvulnerabilityModifier>();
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

        // The cylinder spins for a while: a target who got out of reach, or a Russian Roulette who was hacked or
        // went into a vent in the meantime, turns the shot into a blank.
        var cannotShoot = local.inVent || local.HasModifier<DisabledModifier>(x => !x.CanUseAbilities);
        if (outcome is RouletteOutcome.KillTarget && (cannotShoot || !CanStillHit(local, target)))
        {
            outcome = RouletteOutcome.Blank;
        }

        if (local.inVent)
        {
            local.MyPhysics.ExitAllVents();
        }

        RussianRouletteRole.RpcRecordPull(local, (byte)outcome);

        switch (outcome)
        {
            case RouletteOutcome.KillTarget:
                // Shields, Fairy, Cleric, Veteran alert etc. are handled by the murder pipeline. The Russian
                // Roulette stays where they are: the target may have moved during the spin.
                local.RpcCustomMurder(target, MeetingCheck.OutsideMeeting, teleportMurderer: false);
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

    private bool CanStillHit(PlayerControl shooter, PlayerControl target)
    {
        return target != null && target && !target.HasDied() && !target.Data.Disconnected && !target.inVent &&
               Helpers.GetClosestPlayers(shooter, Distance, false).Contains(target);
    }
}
