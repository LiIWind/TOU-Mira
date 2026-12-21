using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using TownOfUs.Interfaces;
using TownOfUs.Modifiers.Crewmate;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class LilWindJudgeRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITouCrewRole, IWikiDiscoverable, IDoomable, ILoyalCrewmate
{
    public bool CanBeTraitor => false;
    public bool CanBeCrewpostor => false;
    public bool CanBeEgotist => true;
    public bool CanBeOtherEvil => true;

    private MeetingMenu meetingMenu;

    public DoomableType DoomHintType => DoomableType.Trickster;
    public string IdPart => "Judge";

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<CustomButtonWikiDescription> Abilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}RunoffWiki"),
                    RunoffDescription(),
                    LilWindAssets.JudgeRunoffButton)
            ];
        }
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}RunoffWiki"),
                    MiraLocaleManager.Get("MiraApi.AbilityType.SelectiveMeeting"),
                    RunoffDescription(),
                    LilWindAssets.JudgeRunoffButton)
            ];
        }
    }

    public Color RoleColor => TownOfUsColors.Judge;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmatePower;
    public bool IsPowerCrew => false;

    private static string RunoffDescription()
    {
        var options = OptionGroupSingleton<JudgeOptions>.Instance;
        return MiraLocaleManager.Get("TownOfUsMira.Role.JudgeRunoff.WikiDescription")
            .Replace("<defense>", options.DefenseDuration.ToString(TownOfUsPlugin.Culture))
            .Replace("<vote>", options.VoteDuration.ToString(TownOfUsPlugin.Culture));
    }

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(LilWindAssets.JudgeIcon, "TouMira.Role.Crewmate.Judge", 1.45f),
        Icon = LilWindAssets.JudgeIcon,
        OptionsScreenshot = TouBanners.CrewmateRoleBanner,
        MaxRoleCount = 1,
        IntroSound = LilWindAssets.JudgeIntroSound
    };

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);

        if (Player.AmOwner)
        {
            meetingMenu = new MeetingMenu(this, SetActive, MeetingAbilityType.Toggle, LilWindAssets.JudgeActive,
                LilWindAssets.JudgeInactive, IsExempt)
            {
                Position = new Vector3(-0.40f, 0f, -3f)
            };
        }
    }

    public override void OnMeetingStart()
    {
        RoleBehaviourStubs.OnMeetingStart(this);
        if (!Player.AmOwner) return;
        JudgeMeeting.Picks.Clear();
        meetingMenu.GenButtons(MeetingHud.Instance, !JudgeMeeting.UsedThisGame && !Player.HasDied() &&
            !Player.HasModifier<JailedModifier>());
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        if (meetingMenu != null)
        {
            meetingMenu.Dispose();
            MeetingMenu.Instances.Remove(meetingMenu);
            meetingMenu = null!;
        }
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
    }

    private static bool IsExempt(PlayerVoteArea area) =>
        area.PlayerId == PlayerControl.LocalPlayer.PlayerId || !JudgeMeeting.Candidate(area.PlayerId);

    private void SetActive(PlayerVoteArea area, MeetingHud hud)
    {
        if (hud.state != MeetingHud.MeetingStates.NotVoted || !JudgeMeeting.CanPick || IsExempt(area)) return;
        var picks = JudgeMeeting.Picks;
        if (!picks.Remove(area.PlayerId) && picks.Count < 2)
        {
            picks.Add(area.PlayerId);
            TouAudio.PlaySound(LilWindAssets.JudgeSelectSound);
        }
        RefreshSelection();
    }

    public void RefreshSelection()
    {
        if (meetingMenu == null) return;
        foreach (var id in meetingMenu.Actives.Keys)
            meetingMenu.Actives[id] = JudgeMeeting.Picks.Contains(id);
    }

    public void HideSelection() => meetingMenu?.HideButtons();
}