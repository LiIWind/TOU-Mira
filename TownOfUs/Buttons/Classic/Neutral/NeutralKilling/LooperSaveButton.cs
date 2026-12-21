using MiraAPI.GameOptions;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Neutral;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Buttons.Neutral;

public sealed class LooperSaveButton : TownOfUsRoleButton<LooperRole>
{
    private static LooperOptions Options => OptionGroupSingleton<LooperOptions>.Instance;
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.LooperSave");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Looper;
    public override float Cooldown => Options.SaveCooldown;
    public override float EffectDuration => Options.WindowSeconds;
    public override int MaxUses => (int)Options.MaxSaves;
    public override bool ZeroIsInfinite => false;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.LooperSaveButton;
    public override bool IsEffectCancellable() => true;

    public override bool CanUse() => base.CanUse() && !LooperSession.Busy &&
        LooperSession.CanAct(PlayerControl.LocalPlayer) && (!EffectActive || Timer > 0);

    public override void ClickHandler()
    {
        if (CanClick()) OnClick();
    }

    protected override void OnClick() => LooperSession.Request();

    public override void FixedUpdateHandler(PlayerControl playerControl)
    {
        var state = LooperSession.State(playerControl);
        var active = state.Active.HasValue;
        if (UsesLeft != state.Uses) SetUses(state.Uses);
        if (Button && EffectActive != active)
        {
            EffectActive = active;
            OverrideName(active ? MiraLocaleManager.Get("TownOfUsMira.Role.LooperReturn") : Name);
            OverrideSprite(active ? LilWindAssets.LooperReturnButton.LoadAsset() : Sprite.LoadAsset());
        }

        Timer = Mathf.Max(0, (active ? state.ExpiresAt : state.ReadyAt) - Time.time);
        if (!active)
        {
            base.FixedUpdateHandler(playerControl);
            return;
        }

        if (!Button) return;
        if (CanUse()) Button!.SetEnabled();
        else Button!.SetDisabled();
        Button.SetFillUp(Timer, EffectDuration);
        Button.cooldownTimerText.text = Timer.ToString(CooldownTimerFormatString);
        Button.cooldownTimerText.gameObject.SetActive(true);
        FixedUpdate(playerControl);
    }
}
