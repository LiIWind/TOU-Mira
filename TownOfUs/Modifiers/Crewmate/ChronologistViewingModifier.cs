using MiraAPI.Modifiers;

namespace TownOfUs.Modifiers.Crewmate;

public sealed class ChronologistViewingModifier : BaseModifier
{
    private bool released;

    public override string ModifierName => "Chronologist Viewing";
    public override bool HideOnUi => true;
    public override bool? CanVent() => released ? null : false;

    internal void Release()
    {
        released = true;
        if (Initialized && Player) Player.TryRemoveModifier(this);
    }

    public override void OnActivate()
    {
        if (!released && Player.AmOwner) Player.NetTransform.Halt();
    }

    public override void FixedUpdate()
    {
        // A replay can end while this modifier is still queued. Removal first works after OnActivate.
        if (released) RemoveSelf();
    }
}
