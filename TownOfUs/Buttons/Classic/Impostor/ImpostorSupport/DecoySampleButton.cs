using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class DecoySampleButton : TownOfUsRoleButton<DecoyRole, PlayerControl>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.DecoySample", "Sample");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Decoy;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<DecoyOptions>.Instance.SampleCooldown + MapCooldown, 5f, 120f);
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyImpAssets.SampleSprite : TouImpAssets.SampleSprite;

    /// <summary>
    /// Id of the player whose look the next planted body will have.
    /// </summary>
    public byte? SampledId { get; set; }

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance);
    }

    public override bool IsTargetValid(PlayerControl? target)
    {
        return base.IsTargetValid(target) && target?.PlayerId != SampledId;
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            return;
        }

        SampledId = Target.PlayerId;

        var notif = Helpers.CreateAndShowNotification(
            MiraLocaleManager.Get("TownOfUsMira.Role.DecoySampleNotif").Replace("<player>",
                $"{TownOfUsColors.ImpSoft.ToTextColor()}{Target.Data.PlayerName}</color>"),
            Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Undertaker);
        notif.AdjustNotification();
    }
}
