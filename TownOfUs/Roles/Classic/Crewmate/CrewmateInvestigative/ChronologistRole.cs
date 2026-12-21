using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Patches.Stubs;
using TownOfUs.Modules.Chronologist;
using MiraAPI.Roles;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class ChronologistRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    public override bool IsAffectedByComms => false;
    public DoomableType DoomHintType => DoomableType.Perception;
    public string IdPart => "Chronologist";
    public string RoleLongDescription => MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.TabDescription");

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Chronologist;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.ChronologistIcon, "TouMira.Role.Crewmate.Chronologist", 1.45f),
        Icon = LilWindAssets.ChronologistIcon,
        OptionsScreenshot = TouBanners.CrewmateRoleBanner,
        IntroSound = LilWindAssets.ChronologistIntroSound,
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities =>
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.ChronologistReplay"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.ChronologistReplay.WikiDescription"),
            LilWindAssets.ChronologistReplayButton)
    ];

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        if (targetPlayer && targetPlayer.AmOwner) ChronologistSession.ClearRound();
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        TouRoleUtils.ClearTaskHeader(Player);
    }
}
