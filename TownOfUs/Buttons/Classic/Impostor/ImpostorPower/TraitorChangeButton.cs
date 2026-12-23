using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Modules.LilWindRoles;
using TownOfUs.Options.Roles.Impostor;
using TownOfUs.Roles;
using TownOfUs.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Buttons.Impostor;

public sealed class TraitorChangeButton : TownOfUsRoleButton<TraitorRole>
{
    public override string Name => MiraLocaleManager.Get("TownOfUsMira.Role.TraitorChangeRole", "Change Role");
    public override BaseKeybind Keybind => Keybinds.SecondaryAction;
    public override Color TextOutlineColor => TownOfUsColors.Impostor;
    public override float Cooldown => 0.01f;
    public override ButtonLocation Location => ButtonLocation.BottomLeft;
    public override LoadableAsset<Sprite> Sprite => TouImpAssets.TraitorSelect;
    public override bool Enabled(RoleBehaviour? role)
    {
        return base.Enabled(role) && !Role.NoRolesAvailable;
    }

    public override bool ZeroIsInfinite { get; set; } = true;

    public override void ClickHandler()
    {
        if (!CanClick() || Minigame.Instance || PlayerControl.LocalPlayer.HasDied())
        {
            return;
        }

        OnClick();
    }

    protected override void OnClick()
    {
        if (Role.ChosenRoles.Count == 0)
        {
            var excluded = MiscUtils.AllRegisteredRoles
                .Where(x => x is SoloImpostorRole || x.Role == SoloImpostorCover.CoverRole ||
                            x is ISpawnChange { NoSpawn: true } || x.Role is RoleTypes.Impostor || x.IsDead || x is ITownOfUsRole
                {
                    RoleAlignment: RoleAlignment.ImpostorPower
                }).Select(x => x.Role).ToHashSet();

            if (OptionGroupSingleton<TraitorOptions>.Instance.RemoveExistingRoles)
            {
                foreach (var player in PlayerControl.AllPlayerControls)
                {
                    // The previous impostors may already have ghost roles.
                    if (player && player.Data && !player.AmOwner && player.GetRoleWhenAlive() is { } previous && previous)
                    {
                        excluded.Add(previous.Role);
                    }
                }
            }

            var impRoles = TutorialManager.InstanceExists
                ? MiscUtils.GetRegisteredRoles(ModdedRoleTeams.Impostor)
                    .Where(x => !excluded.Contains(x.Role)).Select(x => (ushort)x.Role).ToHashSet()
                : MiscUtils.GetRolesToAssign(ModdedRoleTeams.Impostor, x => !excluded.Contains(x.Role))
                    .Select(x => x.RoleType).ToHashSet();
            var roleList = MiscUtils.GetPotentialRoles()
                .Where(role => role is not ITraitorIgnore { IsIgnored: true } && role is not TraitorRole)
                .Where(role => impRoles.Contains((ushort)role.Role))
                .ToList();
            if (roleList.Count > 0)
            {
                Role.RandomRole = roleList.Random();
                roleList.Shuffle();
                Role.ChosenRoles.AddRange(roleList.Take(3));
            }
        }

        if (!Minigame.Instance)
        {
            if (Role.ChosenRoles.Count == 0)
            {
                Role.NoRolesAvailable = true;
                var notificationText = MiraLocaleManager.Get(
                    "TownOfUsMira.Role.TraitorNoRolesAvailable",
                    "No roles are available for the taking.");

                var notif1 = Helpers.CreateAndShowNotification(
                    $"<b>{TownOfUsColors.ImpSoft.ToTextColor()}{notificationText}</color></b>",
                    Color.white,
                    new Vector3(0f, 1f, -20f),
                    spr: TouRoleIcons.Traitor);

                notif1.AdjustNotification();
                return;
            }
            var traitorMenu = TraitorSelectionMinigame.Create();
            traitorMenu.Open(
                Role.ChosenRoles,
                role =>
                {
                    Role.SelectedRole = role;
                    Role.UpdateRole();
                    traitorMenu.Close();
                },
                Role.RandomRole?.Role
            );
        }
    }
}
