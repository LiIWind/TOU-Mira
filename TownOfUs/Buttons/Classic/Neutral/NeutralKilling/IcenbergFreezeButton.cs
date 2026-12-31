using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using Reactor.Utilities.Extensions;
using TownOfUs.Events.Crewmate;
using TownOfUs.Modifiers;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class IcenbergFreezeButton : TownOfUsRoleButton<IcenbergRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.IcenbergFreeze", "Freeze");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Icenberg;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<IcenbergOptions>.Instance.FreezeCooldown + MapCooldown, 5f, 120f);
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.IcenbergFreezeButton;
    public override ButtonLocation Location => ButtonLocation.BottomRight;
    public override bool ShouldPauseInVent => false;

    // The cooldown starts only once a player is picked; closing the menu costs nothing.
    public override void ClickHandler()
    {
        if (!CanClick())
        {
            return;
        }

        OnClick();
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.NetTransform.Halt();

        var playerMenu = CustomPlayerMenu.Create();
        playerMenu.PhoneUI.GetChild(0).GetComponent<SpriteRenderer>().material =
            PlayerControl.LocalPlayer.cosmetics.currentBodySprite.BodySprite.material;
        playerMenu.PhoneUI.GetChild(1).GetComponent<SpriteRenderer>().material =
            PlayerControl.LocalPlayer.cosmetics.currentBodySprite.BodySprite.material;

        playerMenu.Begin(
            plr => !plr.AmOwner && IcenbergRole.ShownInMenu(plr),
            plr =>
            {
                playerMenu.ForceClose();
                if (plr == null || !CanStillFreeze() || Timer > 0f || !IcenbergRole.ShownInMenu(plr))
                {
                    return;
                }

                if (VeteranEvents.BlockRemoteAbility(plr))
                {
                    return;
                }

                IcenbergRole.RpcFreeze(PlayerControl.LocalPlayer, plr);
                StartSharedCooldown();
            });

        foreach (var panel in playerMenu.potentialVictims)
        {
            panel.PlayerIcon.cosmetics.SetPhantomRoleAlpha(1f);
            if (panel.NameText.text != PlayerControl.LocalPlayer.Data.PlayerName)
            {
                panel.NameText.color = Color.white;
            }
        }
    }

    /// <summary>
    /// The menu can stay open while things change (a meeting, the Icenberg dying or being frozen).
    /// </summary>
    private static bool CanStillFreeze()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data.Role is IcenbergRole && !local.HasDied() && !MeetingHud.Instance &&
               !ExileController.Instance && !local.HasModifier<DisabledModifier>(x => !x.CanUseAbilities);
    }

    /// <summary>
    /// Freeze and Blizzard share one cooldown, as in the original role.
    /// </summary>
    public static void StartSharedCooldown()
    {
        var freeze = CustomButtonSingleton<IcenbergFreezeButton>.Instance;
        var blizzard = CustomButtonSingleton<IcenbergBlizzardButton>.Instance;
        freeze.SetTimer(freeze.Cooldown);
        blizzard.SetTimer(freeze.Cooldown);
    }
}
