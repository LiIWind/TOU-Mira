using MiraAPI.Events.Vanilla.Meeting;
using TownOfUs.Modules.Components;
using Object = UnityEngine.Object;

namespace TownOfUs.Utilities;

/// <summary>
/// Separates real bodies from the fake ones planted by the Decoy. Anything that asks "is this player dead" or interacts
/// with a body must go through here: a fake body can only be reported.
/// MiraAPI's GetBodyById and GetNearestDeadBody(s) are filtered centrally in DeadBodyHelperPatches.
/// </summary>
public static class DeadBodyUtils
{
    public static bool IsFake(DeadBody? body)
    {
        return body != null && body.GetComponent<FakeBodyMarker>() != null;
    }

    public static IEnumerable<DeadBody> RealBodies()
    {
        return Object.FindObjectsOfType<DeadBody>().Where(x => !IsFake(x));
    }

    /// <summary>
    /// Whether a fake body with this player's look is currently on the map.
    /// </summary>
    public static bool HasFake(byte playerId)
    {
        return Object.FindObjectsOfType<DeadBody>().Any(x => x.ParentId == playerId && IsFake(x));
    }

    /// <summary>
    /// When the fake body with this player's look was planted, or null if there is none. With several, the oldest counts.
    /// </summary>
    public static DateTime? GetFakePlantTime(byte playerId)
    {
        return Object.FindObjectsOfType<DeadBody>()
            .Where(x => x.ParentId == playerId && IsFake(x))
            .Select(x => (DateTime?)x.GetComponent<FakeBodyMarker>().PlantedAt)
            .Min();
    }

    /// <summary>
    /// Whether the report has no real body behind it. Also true when the fake is already gone on this client but its
    /// "victim" is alive.
    /// </summary>
    public static bool IsFakeReport(ReportBodyEvent @event)
    {
        return @event.Target != null && @event.Body == null &&
               (!@event.Target.IsDead || HasFake(@event.Target.PlayerId));
    }
}
