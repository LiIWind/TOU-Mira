using System.Text;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameEnd;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using TownOfUs.GameOver;
using TownOfUs.Interfaces;
using TownOfUs.Modules.LilWindRoles;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class SoloImpostorRole(IntPtr cppPtr)
    : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, IUnlovable
{
    public string IdPart => "SoloImpostor";
    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorKilling;
    public DoomableType DoomHintType => DoomableType.Trickster;
    public bool IsUnlovable => true;
    public bool IsDraftable => false;
    public bool HasBetrayed { get; set; }

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.SoloImpostorIcon, "TouMira.Role.Impostor.SoloImpostor", 1.45f),
        Icon = LilWindAssets.SoloImpostorIcon,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner
    };

    public void LobbyStart() => SoloImpostorCover.Clear();

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);
        HasBetrayed = false;
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public override bool DidWin(GameOverReason gameOverReason) =>
        gameOverReason == CustomGameOver.GameOverReason<SoloImpostorGameOver>() && Player && !Player.HasDied();

    // Keep the disguise strictly visual. Gameplay, guesses and the final summary use the real role.
    internal static RoleBehaviour ForTeammate(PlayerControl subject, RoleBehaviour role)
    {
        if (role is not SoloImpostorRole || subject.AmOwner || !PlayerControl.LocalPlayer.IsImpostorAligned())
        {
            return role;
        }

        return SoloImpostorCover.Get(subject) ?? role;
    }

    [HideFromIl2Cpp]
    public StringBuilder SetTabText()
    {
        var text = ITownOfUsRole.SetNewTabText(this);
        if (Player && Player.AmOwner && SoloImpostorCover.Get(Player) is { } cover)
        {
            var name = MiraLocaleManager.Get("TownOfUsMira.Role.SoloImpostorCover")
                .Replace("<role>", cover.GetRoleName());
            text.Append(TownOfUsPlugin.Culture, $"\n<b>{name}</b>");
        }

        return text;
    }

    public string GetAdvancedDescription() => MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription");

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.SoloImpostorBetray"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Interaction"),
            MiraLocaleManager.Get("TownOfUsMira.Role.SoloImpostorBetray.WikiDescription"),
            LilWindAssets.SoloImpostorBetrayButton)
    ];
}
