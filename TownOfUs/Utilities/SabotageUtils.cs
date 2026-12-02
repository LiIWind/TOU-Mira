namespace TownOfUs.Utilities;

public static class SabotageUtils
{
    /// <summary>
    /// Whether any sabotage-like system is currently active (lights, comms, reactor, O2, heli, mushroom mixup, Hex Bomb...).
    /// Door systems are only considered when <paramref name="includeDoors"/> is set.
    /// </summary>
    public static bool IsAnySabotageActive(bool includeDoors)
    {
        if (!ShipStatus.Instance)
        {
            return false;
        }

        foreach (var (type, system) in ShipStatus.Instance.Systems)
        {
            if (system == null)
            {
                continue;
            }

            // The sabotage system aggregates the others (possibly including doors), so look at each system directly.
            if (type == SystemTypes.Sabotage)
            {
                continue;
            }

            if (type is SystemTypes.Doors && !includeDoors)
            {
                continue;
            }

            var activatable = system.TryCast<IActivatable>();
            if (activatable != null && activatable.IsActive)
            {
                return true;
            }
        }

        return false;
    }
}
