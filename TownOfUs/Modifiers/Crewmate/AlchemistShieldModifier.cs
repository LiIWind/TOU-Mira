using UnityEngine;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>Shield from the Alchemist's Shield potion. It blocks every attack until the next meeting.</summary>
public sealed class AlchemistShieldModifier : BaseShieldModifier
{
    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistPotionShield", "Shield");
    public override LoadableAsset<Sprite>? ModifierIcon => LilWindAssets.AlchemistIcon;

    public override void OnDeath(DeathReason reason)
    {
        RemoveSelf();
    }

    public override void OnMeetingStart()
    {
        RemoveSelf();
    }
}
