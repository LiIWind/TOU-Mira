using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using TownOfUs.Options;
using TownOfUs.Roles;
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

    internal static void UpdatePractice(PlayerControl changed, RoleBehaviour role)
    {
        var offline = TutorialManager.InstanceExists;
        if ((!offline && !MultiplayerFreeplayMode.Enabled) || !role || role.IsDead)
        {
            return;
        }

        if (changed.PlayerId == PlayerId)
        {
            if (role is not SoloImpostorRole)
            {
                Clear();
            }
            return;
        }

        if (!offline && !AmongUsClient.Instance.AmHost)
        {
            return;
        }

        // Keep the same cover across meetings. Redraw only if a manual change gives it to a teammate.
        var owner = changed;
        if (role is not SoloImpostorRole)
        {
            if (role.Role != CoverRole || PlayerId is not { } id ||
                MiscUtils.PlayerById(id) is not { Data.Role: SoloImpostorRole } current)
            {
                return;
            }
            owner = current;
        }

        var taken = PlayerControl.AllPlayerControls.ToArray()
            .Where(p => p && p.PlayerId != owner.PlayerId && p.Data is { Disconnected: false, Role: not null })
            .Select(p => (ushort)p.Data.Role.Role).ToList();
        var options = GameOptionsManager.Instance.CurrentGameOptions.RoleOptions;
        var candidates = MiscUtils.AllRegisteredRoles
            .Where(r => r is ITownOfUsRole
            {
                RoleAlignment: RoleAlignment.ImpostorKilling or RoleAlignment.ImpostorPower or
                               RoleAlignment.ImpostorConcealing or RoleAlignment.ImpostorSupport,
                Configuration.ShowInFreeplay: true
            } and not ISpawnChange && !r.IsDead)
            .Select(r => ((ushort)r.Role, options.GetChancePerGame(r.Role), options.GetNumPerGame(r.Role)));
        var cover = SoloImpostorCoverRules.PickPractice(RoleId.Get<SoloImpostorRole>(),
            (ushort)RoleTypes.Impostor, candidates, taken, count => HashRandom.Next(count));
        if (cover == null)
        {
            return;
        }

        if (offline)
        {
            PlayerId = owner.PlayerId;
            CoverRole = (RoleTypes)cover.Value;
        }
        else
        {
            RpcSetCover(PlayerControl.LocalPlayer, owner.PlayerId, cover.Value);
        }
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
