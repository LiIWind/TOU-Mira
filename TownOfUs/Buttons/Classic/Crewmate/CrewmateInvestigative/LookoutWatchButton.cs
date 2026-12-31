using MiraAPI.Hud;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using TownOfUs.Events.Crewmate;
using TownOfUs.Modifiers;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>
/// Picks the player to watch from a list of everyone alive, wherever they are. One player is watched at a time.
/// </summary>
public sealed class WatchButton : TownOfUsRoleButton<LookoutRole>, ILegacyCapable
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.LookoutWatch", "Watch");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Lookout;
    public override float Cooldown => Math.Clamp(OptionGroupSingleton<LookoutOptions>.Instance.WatchCooldown + MapCooldown, 1f, 120f);
    public override int MaxUses => (int)OptionGroupSingleton<LookoutOptions>.Instance.MaxWatches;
    public override LoadableAsset<Sprite> Sprite => LegacyAssets.IsLegacy ? LegacyCrewAssets.WatchSprite : TouCrewAssets.WatchSprite;
    public override bool ShouldPauseInVent => false;
    public int ExtraUses { get; set; }

    // The cooldown and a use are only spent once a player is picked; closing the menu costs nothing.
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
            plr => !plr.AmOwner && !plr.HasDied() && !plr.Data.Disconnected &&
                   !plr.HasModifier<LookoutWatchedModifier>(x => x.Lookout.AmOwner),
            plr =>
            {
                playerMenu.ForceClose();
                if (!plr || !plr.Data || plr.Data.Disconnected || plr.HasDied() || !CanStillWatch() ||
                    Timer > 0f || (LimitedUses && UsesLeft <= 0))
                {
                    return;
                }

                if (VeteranEvents.BlockRemoteAbility(plr))
                {
                    return;
                }

                Watch(plr);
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

    private void Watch(PlayerControl target)
    {
        foreach (var watched in ModifierUtils.GetPlayersWithModifier<LookoutWatchedModifier>(x => x.Lookout.AmOwner).ToList())
        {
            watched.RpcRemoveModifier<LookoutWatchedModifier>();
        }

        target.RpcAddModifier<LookoutWatchedModifier>(PlayerControl.LocalPlayer);

        if (LimitedUses)
        {
            UsesLeft--;
            Button?.SetUsesRemaining(UsesLeft);
        }

        Timer = Cooldown;

        var notif1 = Helpers.CreateAndShowNotification(
            $"<b>{MiraLocaleManager.Get("TownOfUsMira.Role.LookoutWatchViewNotif").Replace("<player>", target.Data.PlayerName)}</b>",
            Color.white, new Vector3(0f, 1f, -20f), spr: TouRoleIcons.Lookout);
        notif1.AdjustNotification();
    }

    /// <summary>The menu can stay open while things change (a meeting, the Lookout dying).</summary>
    private static bool CanStillWatch()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data.Role is LookoutRole && !local.HasDied() && !MeetingHud.Instance &&
               !ExileController.Instance && !local.HasModifier<DisabledModifier>(x => !x.CanUseAbilities);
    }
}
