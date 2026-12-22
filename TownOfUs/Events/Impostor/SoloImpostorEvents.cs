using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Networking;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modules;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Events.Impostor;

public static class SoloImpostorEvents
{
    // Both the laptop and the freeplay role picker bypass the normal lobby allocation.
    [RegisterEvent]
    public static void OnSetRole(SetRoleEvent e) => SoloImpostorCover.UpdatePractice(e.Player, e.Player.Data.Role);

    [RegisterEvent]
    public static void OnChangeRole(ChangeRoleEvent e) => SoloImpostorCover.UpdatePractice(e.Player, e.NewRole);

    // Lock both buttons while the host confirms either attack.
    [RegisterEvent(10000)]
    public static void BeforeMurder(BeforeMurderEvent e)
    {
        if (!e.IsCancelled && !e.IsIndirectAttack && e.InMeeting == MeetingCheck.OutsideMeeting &&
            e.Source.AmOwner && e.Source.IsRole<SoloImpostorRole>() && e.Source != e.Target)
        {
            e.Source.SetKillTimer(e.Source.GetKillCooldown());
        }
    }

    [RegisterEvent(1)]
    public static void AfterMurder(AfterMurderEvent e)
    {
        if (e.Source.Data.Role is not SoloImpostorRole solo || e.Source == e.Target ||
            e.IsIndirectAttack || MeetingHud.Instance)
        {
            return;
        }

        // Only a confirmed teammate kill unlocks retaliation, on every client.
        if (e.Target.GetRoleWhenAlive().IsImpostor())
        {
            solo.HasBetrayed = true;
        }

        // MiraAPI sets the lobby timer on confirmation. Apply the role reduction before Diseased.
        if (e.Source.AmOwner)
        {
            e.Source.SetKillTimer(e.Source.GetKillCooldown());
        }
    }

    [RegisterEvent]
    public static void RoundStart(RoundStartEvent e)
    {
        var local = PlayerControl.LocalPlayer;
        if (!e.TriggeredByIntro && local.IsRole<SoloImpostorRole>() && !local.HasDied())
        {
            local.SetKillTimer(local.GetKillCooldown());
        }
    }
}
