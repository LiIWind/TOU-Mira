using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using Reactor.Utilities;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options;
using TownOfUs.Roles.Neutral;
using UnityEngine;

namespace TownOfUs.Events.Neutral;

public static class SchrodingerCatEvents
{
    /// <summary>
    /// Runs on every client with the same murder, so the Cat's team changes the same way everywhere.
    /// Protections (Medic, Cleric, Mirrorcaster...) run first with lower priorities; a murder they already stopped
    /// does not cost a transformation. The kill button click is not cancelled: the murder has to reach every
    /// client for the change to be synced.
    /// </summary>
    [RegisterEvent(500)]
    public static void BeforeMurderEventHandler(BeforeMurderEvent @event)
    {
        var source = @event.Source;
        var target = @event.Target;
        var cat = SchrodingerCatRole.AsCat(target);

        if (cat == null || @event.IsCancelled || source == target || MeetingHud.Instance || ExileController.Instance)
        {
            return;
        }

        if (source.Data.Role is LooperRole) return;

        var attackerTeam = SchrodingerCatRole.TeamOf(source);
        var outcome = SchrodingerCatRules.Resolve(cat.TransformsLeft, cat.AlliedTeam, cat.AllyId, attackerTeam,
            source.PlayerId);

        switch (outcome)
        {
            case CatAttackOutcome.IgnoredAlly:
                @event.Cancel();
                break;

            case CatAttackOutcome.Transform:
                @event.Cancel();
                cat.TransformsLeft--;
                cat.AlliedTeam = attackerTeam;
                cat.AllyId = source.PlayerId;
                OnTransformed(cat, source);
                break;
        }
    }

    private static void OnTransformed(SchrodingerCatRole cat, PlayerControl attacker)
    {
        if (attacker.AmOwner || cat.Player.AmOwner)
        {
            TouAudio.PlaySound(LilWindAssets.SchrodingerCatTransformSound);
        }

        if (attacker.AmOwner)
        {
            attacker.SetKillTimer(OptionGroupSingleton<GeneralOptions>.Instance.TempSaveCdReset);
            Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.SchrodingerCat, alpha: 0.5f));
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCatAttackerNotif"));
        }

        if (cat.Player.AmOwner)
        {
            Coroutines.Start(MiscUtils.CoFlash(TownOfUsColors.SchrodingerCat, alpha: 0.5f));
            ShowNotification(MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCatJoinedNotif")
                .Replace("<role>", $"{cat.RoleColor.ToTextColor()}{cat.RoleName}</color>"));
        }
    }

    private static void ShowNotification(string message)
    {
        var notif = Helpers.CreateAndShowNotification($"<b>{message}</b>", Color.white, new Vector3(0f, 1f, -20f),
            spr: LilWindAssets.SchrodingerCatIcon);
        notif.AdjustNotification();
    }
}
