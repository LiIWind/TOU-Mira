using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>Takes a Decay vial from a body. The body stays and is not reported; each body works once.</summary>
public sealed class AlchemistCollectButton : TownOfUsRoleButton<AlchemistRole, DeadBody>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.AlchemistCollect", "Collect");
    public override BaseKeybind Keybind => Keybinds.TertiaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Alchemist;

    public override float Cooldown =>
        Math.Clamp(OptionGroupSingleton<AlchemistOptions>.Instance.CollectCooldown + MapCooldown, 0.001f, 120f);

    public override LoadableAsset<Sprite> Sprite => LilWindAssets.AlchemistCollectButton;

    public override DeadBody? GetTarget()
    {
        var body = PlayerControl.LocalPlayer.GetNearestDeadBody(Distance);
        return body != null && Role != null && !Role.UsedBodies.Contains(body.ParentId) ? body : null;
    }

    protected override void OnClick()
    {
        if (Target == null || Role == null || !Role.UsedBodies.Add(Target.ParentId))
        {
            return;
        }

        Role.AddIngredients(new AlchemistIngredients(0, 1, 0));
        TouAudio.PlaySound(LilWindAssets.AlchemistCollectSound);
    }
}
