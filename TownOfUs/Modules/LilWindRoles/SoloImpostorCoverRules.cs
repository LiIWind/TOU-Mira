namespace TownOfUs.Modules.LilWindRoles;

internal static class SoloImpostorCoverRules
{
    internal static (ushort Role, ushort? Cover) Pick(ushort solo, ushort basic,
        IEnumerable<(ushort Id, int Chance, int Count)> candidates, IReadOnlyCollection<ushort> teammates,
        bool freeForAll, ushort? existingCover, Func<int, int> random)
    {
        var enabled = candidates.Where(role => role.Id != solo && role.Id != basic && role.Id != existingCover &&
                                               role.Chance > 0 && role.Count > 0)
            .DistinctBy(role => role.Id).ToList();
        if (teammates.Count > 0 && !freeForAll && existingCover == null)
        {
            // Even when duplicates are allowed, never display another impostor's actual role.
            var free = enabled.Where(role => !teammates.Contains(role.Id)).ToList();
            if (free.Count > 0)
            {
                return (solo, free[random(free.Count)].Id);
            }
        }

        // A forced pick, a short lobby or a full pool must never expose an unmasked solo player.
        var fallback = enabled.Where(role => teammates.Count(id => id == role.Id) < role.Count).ToList();
        return (fallback.Count > 0 ? fallback[random(fallback.Count)].Id : basic, null);
    }
}
