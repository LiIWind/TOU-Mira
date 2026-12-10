using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

/// <summary>Marks the closest player in range; the Strike button takes its place until the mark is gone.</summary>
public sealed class NinjaMarkButton : TownOfUsRoleButton<NinjaRole, PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.NinjaMark", "Mark");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => Math.Max(0.001f, OptionGroupSingleton<NinjaOptions>.Instance.MarkCooldown);
    public override float InitialCooldown => Cooldown;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.NinjaMarkButton;

    public override bool Enabled(RoleBehaviour? role)
    {
        return base.Enabled(role) && Role is { Marked: null };
    }

    public override PlayerControl? GetTarget()
    {
        // Skips a Schrödinger's Cat on the impostors' side: Strike could never hit it.
        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(false, Distance,
            predicate: x => !SchrodingerCatRole.IsAlliedWith(x, PlayerControl.LocalPlayer));
    }

    protected override void OnClick()
    {
        if (Target == null)
        {
            return;
        }

        Role.Marked = Target;
        TouAudio.PlaySound(LilWindAssets.NinjaSound);

        var notificationText = MiraLocaleManager.Get(
                "TownOfUsMira.Role.NinjaMarkNotif",
                "You marked <player>. Strike to teleport to them and kill them.")
            .Replace("<player>", Target.Data.PlayerName);

        var notif = Helpers.CreateAndShowNotification(
            $"<b>{TownOfUsColors.ImpSoft.ToTextColor()}{notificationText}</color></b>",
            Color.white, new Vector3(0f, 1f, -20f), spr: LilWindAssets.NinjaIcon.LoadAsset());
        notif.AdjustNotification();

        CustomButtonSingleton<NinjaStrikeButton>.Instance.SetActive(true, Role);
        SetActive(false, Role);
    }
}
