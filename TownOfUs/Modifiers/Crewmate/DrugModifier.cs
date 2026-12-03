using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Modifiers.Crewmate;

public enum DrugType
{
    Speed,
    Slowness,
    Confusion,
    Blindness
}

/// <summary>
/// The effect of a Drug Dealer's substance. Confusion is handled in DrunkPhysicsPatch.
/// </summary>
public sealed class DrugModifier(DrugType drug) : TimedModifier
{
    public override string ModifierName => DrugDealerRole.GetDrugName(Drug);
    public override LoadableAsset<Sprite>? ModifierIcon => TouRoleIcons.Poisoner;
    public override float Duration => OptionGroupSingleton<DrugDealerOptions>.Instance.DrugDuration;

    // A new drug replaces the old one, see FixedUpdate.
    public override bool Unique => false;

    public DrugType Drug { get; } = drug;

    public float SpeedFactor => Drug switch
    {
        DrugType.Speed => OptionGroupSingleton<DrugDealerOptions>.Instance.SpeedMultiplier,
        DrugType.Slowness => OptionGroupSingleton<DrugDealerOptions>.Instance.SlownessMultiplier,
        _ => 1f
    };

    public float VisionFactor => Drug is DrugType.Blindness
        ? OptionGroupSingleton<DrugDealerOptions>.Instance.BlindnessVision
        : 1f;

    public override string GetDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.DrugDealer{Drug}Description");
    }

    public override void FixedUpdate()
    {
        // Only the newest drug works. Checked here, as drugs added at the same time cannot see each other any earlier.
        if (Player.GetModifiers<DrugModifier>().Last() != this)
        {
            RemoveSelf();
            return;
        }

        base.FixedUpdate();
    }

    public override void OnDeath(DeathReason reason)
    {
        RemoveSelf();
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }
}
