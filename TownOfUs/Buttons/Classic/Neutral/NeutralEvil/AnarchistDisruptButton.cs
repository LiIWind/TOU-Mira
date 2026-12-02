using MiraAPI.GameOptions;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class AnarchistDisruptButton : TownOfUsRoleButton<AnarchistRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.AnarchistDisrupt", "Disrupt");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Anarchist;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<AnarchistOptions>.Instance.DisruptCooldown + MapCooldown, 5f, 120f);
    public override int MaxUses => (int)OptionGroupSingleton<AnarchistOptions>.Instance.DisruptUsesPerGame;
    public override LoadableAsset<Sprite> Sprite => TouNeutAssets.JesterPokeSprite;

    public override bool Enabled(RoleBehaviour? role)
    {
        return base.Enabled(role) && MaxUses > 0;
    }

    public override bool CanUse()
    {
        return base.CanUse() && !SabotageUtils.IsAnySabotageActive(false);
    }

    protected override void OnClick()
    {
        if (!ShipStatus.Instance)
        {
            return;
        }

        var lights = OptionGroupSingleton<AnarchistOptions>.Instance.DisruptSabotageType switch
        {
            AnarchistSabotageType.Lights => true,
            AnarchistSabotageType.Comms => false,
            _ => UnityEngine.Random.value < 0.5f
        };

        // Not every map has lights (e.g. Fungle); fall back to comms.
        if (lights && !ShipStatus.Instance.Systems.ContainsKey(SystemTypes.Electrical))
        {
            lights = false;
        }

        ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Sabotage,
            (byte)(lights ? SystemTypes.Electrical : SystemTypes.Comms));
    }
}
