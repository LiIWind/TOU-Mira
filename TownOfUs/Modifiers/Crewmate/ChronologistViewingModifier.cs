using MiraAPI.Modifiers;

namespace TownOfUs.Modifiers.Crewmate;

public sealed class ChronologistViewingModifier : BaseModifier
{
    public override string ModifierName => "Chronologist Viewing";
    public override bool HideOnUi => true;
    public override bool? CanVent() => false;

    public override void OnActivate()
    {
        if (Player.AmOwner) Player.NetTransform.Halt();
    }
}
