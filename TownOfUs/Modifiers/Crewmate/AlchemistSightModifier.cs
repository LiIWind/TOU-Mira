using MiraAPI.GameOptions;
using MiraAPI.Modifiers.Types;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>The Sight potion: bigger vision that ignores the lights sabotage, see VisionPatch.</summary>
public sealed class AlchemistSightModifier : TimedModifier
{
    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistPotionSight", "Sight");
    public override LoadableAsset<Sprite>? ModifierIcon => LilWindAssets.AlchemistIcon;
    public override float Duration => OptionGroupSingleton<AlchemistOptions>.Instance.SightDuration;
    public override bool AutoStart => true;

    public override void OnDeath(DeathReason reason)
    {
        RemoveSelf();
    }
}
