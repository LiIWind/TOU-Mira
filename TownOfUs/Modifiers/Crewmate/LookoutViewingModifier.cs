using MiraAPI.GameOptions;
using MiraAPI.Modifiers.Types;
using TownOfUs.Options.Roles.Crewmate;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>
/// Local only: the Lookout sees through the watched player's eyes (camera and vision follow them) while standing still.
/// </summary>
public sealed class LookoutViewingModifier(PlayerControl target) : TimedModifier
{
    public override string ModifierName => "Lookout Viewing";
    public override bool HideOnUi => true;
    public override float Duration => OptionGroupSingleton<LookoutOptions>.Instance.ViewDuration;

    public PlayerControl Target { get; } = target;

    // Speed is held at zero in PlayerSpeedPatch.
    public override void OnActivate()
    {
        if (!Player.AmOwner)
        {
            return;
        }

        try { Player.NetTransform.Halt(); } catch { /* ignored */ }

        if (Minigame.Instance)
        {
            Minigame.Instance.Close();
        }

        if (MapBehaviour.Instance)
        {
            MapBehaviour.Instance.Close();
        }

        FollowCamera(Target);
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();

        if (Player.AmOwner && (Target == null || Target.HasDied() || Target.Data == null || Target.Data.Disconnected))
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
        if (Player.AmOwner)
        {
            try { Player.NetTransform.Halt(); } catch { /* ignored */ }
            FollowCamera(Player);
        }
    }

    private void FollowCamera(PlayerControl who)
    {
        if (who == null)
        {
            return;
        }

        if (HudManager.InstanceExists)
        {
            HudManager.Instance.PlayerCam.SetTarget(who);
        }

        try
        {
            if (Player.lightSource != null)
            {
                Player.lightSource.transform.SetParent(who.transform);
                Player.lightSource.Initialize(who.Collider.offset / 2f);
            }
        }
        catch { /* ignored */ }
    }
}
