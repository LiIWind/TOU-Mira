using MiraAPI.GameOptions;
using TownOfUs.Modules.Chronologist;
using TownOfUs.Options.Roles.Crewmate;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

public sealed class ChronologistReplayButton : TownOfUsRoleButton<ChronologistRole>
{
    private static ChronologistOptions Options => OptionGroupSingleton<ChronologistOptions>.Instance;
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.ChronologistReplay");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Chronologist;
    public override float Cooldown => Math.Clamp(Options.ReplayCooldown + MapCooldown, 1f, 120f);
    public override float EffectDuration => Options.HistorySeconds;
    public override int MaxUses => (int)Options.MaxUses;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.ChronologistReplayButton;
    internal void ShowViewing(bool active) => OverrideSprite(active ? LilWindAssets.ChronologistViewing : Sprite);

    public override bool CanUse() => base.CanUse() && ChronologistSession.CanStart();

    public override void ClickHandler()
    {
        if (!CanClick()) return;
        var uses = UsesLeft;
        var timer = Timer;
        base.ClickHandler();
        if (ChronologistSession.Playing) return;

        ChronologistSession.StopVisuals();
        SetUses(uses);
        Timer = timer;
        EffectActive = false;
    }

    protected override void OnClick() => ChronologistSession.TryStart(this);

    public override void OnEffectEnd()
    {
        ChronologistSession.StopVisuals(completed: !EffectActive);
        base.OnEffectEnd();
    }
}
