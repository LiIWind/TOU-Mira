using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using TownOfUs.Options;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Modules.LilWindRoles;

/// <summary>One host-selected disguise for the entire game. Only the real role is assigned to the player.</summary>
public static class SoloImpostorCover
{
    public static byte? PlayerId { get; private set; }
    public static RoleTypes? CoverRole { get; private set; }

    public static RoleBehaviour? Get(PlayerControl player) =>
        player && player.PlayerId == PlayerId && CoverRole is { } cover ? RoleManager.Instance.GetRole(cover) : null;

    public static void Clear()
    {
        PlayerId = null;
        CoverRole = null;
    }

    internal static void Assign(Dictionary<byte, RoleTypes> assignments)
    {
        var solo = (RoleTypes)RoleId.Get<SoloImpostorRole>();
        if (!assignments.ContainsValue(solo))
        {
            return;
        }

        var options = GameOptionsManager.Instance.CurrentGameOptions.RoleOptions;
        var assigned = assignments.Where(pair => pair.Value != solo && MiscUtils.PlayerById(pair.Key)?.Data?.Disconnected == false)
            .Select(pair => RoleManager.Instance.GetRole(pair.Value)).ToList();
        var teammates = assigned.Where(other => other.IsImpostor()).Select(other => (ushort)other.Role).ToList();
        var candidates = MiscUtils.SpawnableRoles
            .Where(role => role is ICustomRole { Team: ModdedRoleTeams.Impostor } and not ISpawnChange &&
                           !role.IsDead && !assigned.Any(other => MiscUtils.AreRolesExclusive(role, other)))
            .Select(role => ((ushort)role.Role, options.GetChancePerGame(role.Role), options.GetNumPerGame(role.Role)))
            .ToList();
        ushort? cover = null;

        foreach (var (id, role) in assignments)
        {
            if (role != solo || MiscUtils.PlayerById(id) is not { Data.Disconnected: false } player)
            {
                continue;
            }

            var pick = SoloImpostorCoverRules.Pick((ushort)solo, (ushort)RoleTypes.Impostor, candidates, teammates,
                OptionGroupSingleton<GeneralOptions>.Instance.FFAImpostorMode, cover, count => HashRandom.Next(count));
            if (pick.Cover is { } disguise)
            {
                // Send before SetRole so that even the initial task description has the correct cover.
                cover = disguise;
                RpcSetCover(PlayerControl.LocalPlayer, id, disguise);
            }
            player.RpcSetRole((RoleTypes)pick.Role);
            teammates.Add(pick.Role);
        }
    }

    [MethodRpc((uint)TownOfUsRpc.SoloImpostorCover)]
    public static void RpcSetCover(PlayerControl host, byte playerId, ushort coverRole)
    {
        if (!host.IsHost())
        {
            MiscUtils.RunAnticheatWarning(host);
            return;
        }

        PlayerId = playerId;
        CoverRole = (RoleTypes)coverRole;
    }
}
