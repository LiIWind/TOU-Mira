using MiraAPI.GameOptions;
using TownOfUs.Options.Roles.Crewmate;
using MiraAPI.Utilities;
using TownOfUs.Modules.Components;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

public sealed class ForensicInspectButton : TownOfUsRoleButton<ForensicRole, CrimeSceneComponent>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.ForensicInspect", "Inspect");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Forensic;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<ForensicOptions>.Instance.ExamineCooldown + MapCooldown, 1f, 120f);
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyCrewAssets.InspectSprite : TouCrewAssets.InspectSprite;

    public override bool IsTargetValid(CrimeSceneComponent? target)
    {
        return base.IsTargetValid(target) && target!.DeadPlayer && !Role.AllInspected.Contains(target.DeadPlayer!.PlayerId);
    }

    public override CrimeSceneComponent? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetNearestObjectOfType<CrimeSceneComponent>(Distance,
            Helpers.CreateFilter(Constants.NotShipMask));
    }

    public override void SetOutline(bool active)
    {
        // placeholder
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            return;
        }

        var victimId = Target.DeadPlayer!.PlayerId;
        Role.AllInspected.Add(victimId);
        Role.InspectedVictims.Add(victimId);
        var notif1 = Helpers.CreateAndShowNotification(
            $"{MiraLocaleManager.Get("TownOfUsMira.Role.ForensicInspectNotif").Replace("<player>", $"{TownOfUsColors.Forensic.ToTextColor()}{Target.DeadPlayer!.Data.PlayerName}</color>")}",
            Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Forensic);
        notif1.AdjustNotification();
    }
}