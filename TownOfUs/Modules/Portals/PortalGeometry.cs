using MiraAPI.Modifiers;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modifiers.Game.Universal;
using TownOfUs.Modifiers.Impostor;
using TownOfUs.Roles.Neutral;
using UnityEngine;
using static TownOfUs.Modules.LilWindRoles.PortalRules;

namespace TownOfUs.Modules.Portals;

internal static class PortalGeometry
{
    internal static Point At(Vector2 v) => new(v.x, v.y);

    internal static bool CanMove(PlayerControl p) =>
        ShipStatus.Instance && !MeetingHud.Instance && !ExileController.Instance && !TimeLordRewindSystem.IsRewinding &&
        p && p.Data && !p.Data.Disconnected && !p.HasDied() && p.Collider && p.Collider.enabled &&
        !p.inVent && !p.isKilling && !p.IsInTargetingAnimState() && !ModCompatibility.GetPlayerElevator(p).Item1 &&
        (!p.AmOwner || (p.CanMove && !Minigame.Instance)) &&
        !PelicanRole.IsSwallowed(p) && !p.HasModifierOfType<IUntransportable>() &&
        !p.HasModifier<PuppeteerControlModifier>() && !p.HasModifier<ParasiteInfectedModifier>() &&
        !p.HasModifier<PlumberTrappedModifier>() && !p.HasModifier<LookoutViewingModifier>() &&
        !p.HasModifier<SniperAimingModifier>();

    internal static bool CanTravel(PlayerControl p) => CanMove(p) && !p.HasModifier<ImmovableModifier>();

    internal static bool CanStandAt(PlayerControl p, Vector2 feet)
    {
        if (!p.Collider || !At(feet).Valid) return false;
        var center = feet + ((Vector2)p.Collider.bounds.center - p.GetTruePosition());
        if (!At(center).Valid) return false;
        if (MiscUtils.GetCurrentMap == ExpandedMapNames.Polus && NoclipGeometry.PolusMask is { } mask &&
            !mask.IsWalkable(center.x, center.y)) return false;
        return NoclipGeometry.Fits(center, .9f * NoclipGeometry.PlayerRadius(p), NoclipGeometry.BlockingMask());
    }

    internal static bool Visible(PlayerControl p, Vector2 feet) =>
        !PhysicsHelpers.AnythingBetween(p.Collider, p.GetTruePosition(), feet, Constants.ShipAndAllObjectsMask, false);

    internal static bool NearOwner(PlayerControl p, Vector2 feet)
    {
        var current = p.GetTruePosition();
        return (feet - current).sqrMagnitude <= 1f && Visible(p, feet) &&
               MiscUtils.GetRoomName(current) == MiscUtils.GetRoomName(feet);
    }
}
