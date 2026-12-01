using MiraAPI.GameOptions;
using MiraAPI.Modifiers.Types;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Modifiers.Impostor;

/// <summary>
/// Mark placed on a player who completed a corrupted task. Only Impostors can see it (as an outline).
/// With a duration of 0 the mark lasts until the next meeting starts.
/// </summary>
public sealed class CorruptedMarkModifier : TimedModifier
{
    public override string ModifierName => "Corrupted";
    public override bool HideOnUi => true;
    public override float Duration => OptionGroupSingleton<CorruptorOptions>.Instance.MarkDuration;
    public override bool AutoStart => Duration > 0f;

    private static bool OutlineVisible => PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.IsImpostorAligned();

    public override void FixedUpdate()
    {
        base.FixedUpdate();

        if (!Player)
        {
            RemoveSelf();
            return;
        }

        if (OutlineVisible)
        {
            Player.cosmetics.SetOutline(true, new Il2CppSystem.Nullable<Color>(TownOfUsColors.Corruptor));
        }
    }

    public override void OnDeath(DeathReason reason)
    {
        if (Player)
        {
            Player.cosmetics.SetOutline(false, new Il2CppSystem.Nullable<Color>(TownOfUsColors.Corruptor));
        }
    }

    public override void OnDeactivate()
    {
        if (Player)
        {
            Player.cosmetics.SetOutline(false, new Il2CppSystem.Nullable<Color>(TownOfUsColors.Corruptor));
        }
    }
}
