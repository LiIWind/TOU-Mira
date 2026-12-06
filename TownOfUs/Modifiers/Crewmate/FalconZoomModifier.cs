using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using TownOfUs.Buttons.Crewmate;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Patches;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>
/// Only added on the Falcon's own client, nobody else needs to know about the zoom.
/// </summary>
public sealed class FalconZoomModifier : TimedModifier
{
    public override string ModifierName => "Wingman";
    public override float Duration => OptionGroupSingleton<FalconOptions>.Instance.WingmanDuration;
    public override bool HideOnUi => true;

    public static bool LightsSabotaged =>
        ShipStatus.Instance &&
        ShipStatus.Instance.Systems.TryGetValue(SystemTypes.Electrical, out var system) &&
        system.TryCast<SwitchSystem>() is { IsActive: true };

    /// <summary>
    /// The zoom turns off the shadows, so it would see past anything that takes vision away: lights, or the
    /// Eclipsal's blind.
    /// </summary>
    public static bool VisionBlocked(PlayerControl player) =>
        LightsSabotaged || (player && player.HasModifier<EclipsalBlindModifier>());

    public override void OnActivate()
    {
        HudManagerPatches.AdjustCameraSize(OptionGroupSingleton<FalconOptions>.Instance.WingmanRange);
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if (VisionBlocked(Player))
        {
            StopTimer();
        }
    }

    public override void OnDeath(DeathReason reason)
    {
        StopTimer();
    }

    public override void OnMeetingStart()
    {
        StopTimer();
    }

    public override void OnDeactivate()
    {
        // A meeting resets the zoom on its own.
        if (HudManagerPatches.Zooming)
        {
            HudManagerPatches.AdjustCameraSize(3f);
        }

        var button = CustomButtonSingleton<FalconWingmanButton>.Instance;
        if (button.EffectActive)
        {
            button.ResetCooldownAndOrEffect();
        }
    }
}
