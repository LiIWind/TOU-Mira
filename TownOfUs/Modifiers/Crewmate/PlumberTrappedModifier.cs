using MiraAPI.GameOptions;
using MiraAPI.Modifiers.Types;
using TownOfUs.Options.Roles.Crewmate;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>Caught in a Plumber's trapped vent: stuck in place for a moment, and unable to vent.</summary>
public sealed class PlumberTrappedModifier : TimedModifier
{
    public override string ModifierName => "Plumber Trapped";
    public override bool HideOnUi => true;
    public override float Duration => OptionGroupSingleton<PlumberOptions>.Instance.TrapStunDuration;

    // Speed is held at zero in PlayerSpeedPatch.
    public override void OnActivate()
    {
        if (Player.AmOwner)
        {
            Player.NetTransform.Halt();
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
}
