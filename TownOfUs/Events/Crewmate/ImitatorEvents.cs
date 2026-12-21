using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using TownOfUs.Events.TouEvents;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Events.Crewmate;

public static class ImitatorEvents
{
    [RegisterEvent(-1000)]
    public static void RoundStartEventHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            return;
        }

        var imitatorRoles = CustomRoleUtils.GetActiveRolesOfType<ImitatorRole>();

        if (imitatorRoles.Any())
        {
            foreach (var imitatorPlayer in imitatorRoles.Where(x => !x.Player.HasModifier<ImitatorCacheModifier>()))
            {
                imitatorPlayer.Player.AddModifier<ImitatorCacheModifier>();
            }
        }

        var imitators = ModifierUtils.GetActiveModifiers<ImitatorCacheModifier>(x => !x.Player.HasDied() && x.Player.IsCrewmate());

        if (!imitators.Any())
        {
            return;
        }

        foreach (var mod in imitators.Where(x => x.Player.AmOwner))
        {
            mod.UpdateRole();
        }
    }

    [RegisterEvent(1)]
    public static void ChangeRoleHandler(ChangeRoleEvent @event)
    {
        if (!PlayerControl.LocalPlayer)
        {
            return;
        }

        var player = @event.Player;

        if (!@event.NewRole.IsCrewmate())
        {
            player.TryRemoveModifier<ImitatorCacheModifier>();
            return;
        }

        if (@event.OldRole != null && player.HasModifier<ImitatorCacheModifier>())
        {
            Reactor.Utilities.Coroutines.Start(RefreshProtection(player));
        }
    }

    private static System.Collections.IEnumerator RefreshProtection(PlayerControl player)
    {
        // MiraAPI applies pending modifier removals in FixedUpdate.
        yield return new UnityEngine.WaitForFixedUpdate();
        if (player.HasDied() || !player.HasModifier<ImitatorCacheModifier>())
        {
            yield break;
        }

        var shield = player.GetModifier<MedicShieldModifier>();
        foreach (var medic in CustomRoleUtils.GetActiveRolesOfType<MedicRole>())
        {
            if (!medic.IsProtecting || medic.Shielded != player || medic.Player.HasDied())
            {
                continue;
            }

            shield ??= player.AddModifier<MedicShieldModifier>(medic.Player);
            if (shield != null && !shield.AllMedics.Contains(medic.Player))
            {
                shield.AllMedics.Add(medic.Player);
            }
        }
    }
}
