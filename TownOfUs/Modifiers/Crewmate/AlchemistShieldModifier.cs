using TownOfUs.Modules.Anims;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Modifiers.Crewmate;

/// <summary>Shield from the Alchemist's Shield potion. It blocks every attack until the next meeting.</summary>
public sealed class AlchemistShieldModifier : BaseShieldModifier
{
    private GameObject? _shieldRoot;

    public override string ModifierName => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistPotionShield", "Shield");
    public override LoadableAsset<Sprite>? ModifierIcon => LilWindAssets.AlchemistIcon;

    public override void OnActivate()
    {
        if (!Player.AmOwner || Player != PlayerControl.LocalPlayer)
        {
            return;
        }

        var shield = AnimStore.SpawnAnimBody(Player, TouAssets.MedicShield, false, -1.1f, -0.1f, 1.5f);
        // SpawnAnimBody creates a dedicated holder under the player's cosmetics.
        _shieldRoot = shield.transform.parent.gameObject;
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if (_shieldRoot != null)
        {
            _shieldRoot.SetActive(IsVisible && !MeetingHud.Instance && Player.Data.Role is AlchemistRole &&
                                  !Player.IsConcealed());
        }
    }

    public override void OnDeactivate()
    {
        if (_shieldRoot != null)
        {
            UnityEngine.Object.Destroy(_shieldRoot);
            _shieldRoot = null;
        }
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
