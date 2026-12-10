using MiraAPI.GameOptions;
using TownOfUs.Options;
using TownOfUs.Options.Modifiers.Alliance;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

/// <summary>The Pelican's only attack: swallows the closest player instead of killing them.</summary>
public sealed class PelicanSwallowButton : TownOfUsKillRoleButton<PelicanRole, PlayerControl>, IDiseaseableButton,
    IKillButton
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.PelicanSwallow", "Swallow");
    public override BaseKeybind Keybind => Keybinds.PrimaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Pelican;

    public override float Cooldown =>
        Math.Clamp(OptionGroupSingleton<PelicanOptions>.Instance.SwallowCooldown + MapCooldown, 5f, 120f);

    public override LoadableAsset<Sprite> Sprite => LilWindAssets.PelicanSwallowButton;
    public override bool ShouldPauseInVent => false;

    public void SetDiseasedTimer(float multiplier)
    {
        SetTimer(Cooldown * multiplier);
    }

    public override bool CanUse()
    {
        return base.CanUse() && PelicanRole.CanSwallowMore(PlayerControl.LocalPlayer);
    }

    public override void FixedUpdateHandler(PlayerControl playerControl)
    {
        base.FixedUpdateHandler(playerControl);

        var count = PelicanRole.SwallowedBy(PlayerControl.LocalPlayer.PlayerId).Count;
        if (count != _shownCount)
        {
            _shownCount = count;
            OverrideName(count > 0 ? $"{Name} ({count})" : Name);
        }
    }

    private int _shownCount;
    private bool _blocked;

    // The base click sets the full cooldown after OnClick, so the short one goes on afterwards.
    public override void ClickHandler()
    {
        _blocked = false;
        base.ClickHandler();
        if (_blocked)
        {
            _blocked = false;
            SetTimer(OptionGroupSingleton<GeneralOptions>.Instance.TempSaveCdReset);
        }
    }

    protected override void OnClick()
    {
        if (Target == null || !PelicanRole.CanBeSwallowed(Target))
        {
            return;
        }

        var target = Target;
        PelicanRole.RpcSwallow(PlayerControl.LocalPlayer, target);

        // A shield or another protection stopped it: only the short cooldown, as with a saved kill.
        _blocked = !PelicanRole.IsSwallowed(target);
    }

    public override PlayerControl? GetTarget()
    {
        if (!OptionGroupSingleton<LoversOptions>.Instance.LoversKillEachOther && PlayerControl.LocalPlayer.IsLover())
        {
            return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance, false,
                x => !x.IsLover() && PelicanRole.CanBeSwallowed(x));
        }

        return PlayerControl.LocalPlayer.GetClosestLivingPlayer(true, Distance, false, PelicanRole.CanBeSwallowed);
    }
}
