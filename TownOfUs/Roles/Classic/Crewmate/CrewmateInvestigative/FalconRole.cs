using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Roles;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class FalconRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public override bool IsAffectedByComms => false;
    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Falcon";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Falcon;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.FalconIcon, "TouMira.Role.Crewmate.Falcon", 1.45f),
        Icon = LilWindAssets.FalconIcon,
        OptionsScreenshot = TouBanners.CrewmateRoleBanner,
        IntroSound = LilWindAssets.FalconSound
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.FalconWingman", "Wingman"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.FalconWingman.WikiDescription"),
            LilWindAssets.FalconWingmanButton)
    ];
}
