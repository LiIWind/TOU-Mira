using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Patches.Stubs;
using TownOfUs.Modules.Portals;
using MiraAPI.Roles;
using TownOfUs.Options.Roles.Impostor;
using UnityEngine;

namespace TownOfUs.Roles.Impostor;

public sealed class PortalmasterRole(IntPtr cppPtr) : ImpostorRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Portalmaster";

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        if (targetPlayer) PortalRuntime.ClearOwner(targetPlayer.PlayerId, true);
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Impostor;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;
    public RoleAlignment RoleAlignment => RoleAlignment.ImpostorSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        UseVanillaKillButton = true,
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.PortalmasterIcon, "TouMira.Role.Impostor.Portalmaster", 1.45f),
        Icon = LilWindAssets.PortalmasterIcon,
        OptionsScreenshot = TouBanners.ImpostorRoleBanner,
        IntroSound = LilWindAssets.PortalmasterIntroSound,
        CanUseVent = OptionGroupSingleton<PortalmasterOptions>.Instance.CanVent
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.PortalmasterPlaceA"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.PortalmasterPlace.WikiDescription"),
            LilWindAssets.PortalPlaceAButton)
    ];
}
