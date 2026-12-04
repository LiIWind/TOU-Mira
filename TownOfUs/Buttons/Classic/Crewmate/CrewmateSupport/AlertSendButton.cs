using MiraAPI.Modifiers;
using TownOfUs.Modifiers;
using TownOfUs.Modules.Components;
using TownOfUs.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Buttons.Crewmate;

/// <summary>
/// One use, which AlertEvents gives back every round.
/// </summary>
public sealed class AlertSendButton : TownOfUsRoleButton<AlertRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.AlertSend", "Announce");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Alert;
    public override float Cooldown => 10f;
    public override int MaxUses => 1;
    public override LoadableAsset<Sprite> Sprite => LilWindAssets.AlertSendButton;

    // The use is only spent once the message has been sent, not when the window opens.
    public override void ClickHandler()
    {
        if (CanClick())
        {
            OnClick();
        }
    }

    protected override void OnClick()
    {
        PlayerControl.LocalPlayer.NetTransform.Halt();
        AlertWindow.Open(Send);
    }

    private void Send(string message)
    {
        // Things may have changed while the window was open.
        var local = PlayerControl.LocalPlayer;
        if (local.HasDied() || local.Data.Role is not AlertRole || UsesLeft <= 0 || MeetingHud.Instance ||
            ExileController.Instance || local.HasModifier<DisabledModifier>(x => !x.CanUseAbilities))
        {
            return;
        }

        AlertRole.RpcSendAlert(local, message);
        SetTimer(Cooldown);
        SetUses(UsesLeft - 1);
    }
}
