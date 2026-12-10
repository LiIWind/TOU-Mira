using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
using TownOfUs.Achievements;
using TownOfUs.Modules;
using TownOfUs.Modules.Components;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class ForensicRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable, IBodyReportChat
{
    public override bool IsAffectedByComms => false;

    /// <summary>Victims whose crime scene was inspected this round, reported at the next meeting.</summary>
    [HideFromIl2Cpp] public List<byte> InspectedVictims { get; init; } = [];

    /// <summary>Victims already inspected this game, so a scene is only inspected once.</summary>
    [HideFromIl2Cpp] public HashSet<byte> AllInspected { get; init; } = [];

    public DoomableType DoomHintType => DoomableType.Insight;
    public string IdPart => "Forensic";

    public string GetAdvancedDescription()
    {
        return
            MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
            MiscUtils.AppendOptionsText(GetType());
    }

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities
    {
        get
        {
            return
            [
                new(MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Inspect", "Inspect"),
                    MiraLocaleManager.Get($"MiraApi.AbilityType.Interaction"),
                    MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}Inspect.WikiDescription"),
                    TouCrewAssets.InspectSprite)
            ];
        }
    }

    public Color RoleColor => TownOfUsColors.Forensic;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Forensic, "TouMira.Role.Crewmate.Forensic", 1.45f),
        Icon = TouRoleIcons.Forensic,
        OptionsScreenshot = TouBanners.ForensicRoleBanner,
        IntroSound = TouAudio.QuestionSound
    };

    public void LobbyStart()
    {
        InspectedVictims.Clear();
        AllInspected.Clear();

        CrimeSceneComponent.Clear();
    }

    public override void Initialize(PlayerControl player)
    {
        RoleBehaviourStubs.Initialize(this, player);

        if (CrimeSceneComponent._crimeScenes.Count == 0)
        {
            return;
        }

        foreach (var scene in CrimeSceneComponent._crimeScenes)
        {
            if (scene == null || scene.gameObject == null || !scene.gameObject)
            {
                continue;
            }

            scene.gameObject.SetActive(false);
        }
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);

        InspectedVictims.Clear();
        AllInspected.Clear();
    }

    /// <summary>
    /// For each scene inspected this round: the killer's role, and three names, one of them the killer's.
    /// </summary>
    public void ShowInspectReports()
    {
        if (InspectedVictims.Count == 0)
        {
            return;
        }

        var title = $"<color=#{TownOfUsColors.Forensic.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.ForensicMessageTitle")}</color>";
        foreach (var victimId in InspectedVictims)
        {
            var victim = MiscUtils.PlayerById(victimId);
            var victimName = victim ? victim!.Data.PlayerName : "?";
            var killerId = GameHistory.KilledPlayers.LastOrDefault(x => x.VictimId == victimId)?.KillerId;
            var killer = killerId.HasValue ? MiscUtils.PlayerById(killerId.Value) : null;

            string text;
            if (killer == null || killer.PlayerId == victimId)
            {
                text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicInspectNoKiller").Replace("<deadPlayer>", victimName);
            }
            else
            {
                var role = killer.GetModifierOfType<ICachedRole>()?.CachedRole ?? killer.GetRoleWhenAlive();

                // Two others, the living first, so the dead do not give the list away.
                var others = PlayerControl.AllPlayerControls.ToArray()
                    .Where(x => x && x.Data && !x.Data.Disconnected && x.PlayerId != killer.PlayerId &&
                                x.PlayerId != victimId && x != Player)
                    .OrderBy(x => x.HasDied() ? 1 : 0).ThenBy(_ => UnityEngine.Random.value)
                    .Take(2);
                var names = others.Append(killer).OrderBy(_ => UnityEngine.Random.value)
                    .Select(x => $"{TownOfUsColors.Forensic.ToTextColor()}{x.Data.PlayerName}</color>");

                text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicInspectReport")
                    .Replace("<deadPlayer>", victimName)
                    .Replace("<role>", MiscUtils.GetReliableHyperlinkText(role))
                    .Replace("<suspects>", string.Join(", ", names));
            }

            MiscUtils.AddFakeChat(PlayerControl.LocalPlayer.Data, title, text, false, true);
        }

        InspectedVictims.Clear();
    }

    public bool ReportEnabled => OptionGroupSingleton<ForensicOptions>.Instance.ForensicReportOn;

    public string BodyReportTitle => $"<color=#{TownOfUsColors.Forensic.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.ForensicMessageTitle")}</color>";

    [HideFromIl2Cpp]
    public string ParseReport(BodyReport br)
    {
        string text;
        if (br.Killer is not { } killer)
        {
            text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodyError");
        }
        else if (br.KillAge > OptionGroupSingleton<ForensicOptions>.Instance.ForensicFactionDuration * 1000 &&
            OptionGroupSingleton<ForensicOptions>.Instance.ForensicFactionDuration > 0)
        {
            text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodyOld");
        }
        else if (killer.PlayerId == br.Body!.PlayerId)
        {
            text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodySuicide");
        }
        else
        {
            TouAchievements.RightOnTime.Unlock();

            if (br.KillAge < OptionGroupSingleton<ForensicOptions>.Instance.ForensicRoleDuration * 1000)
            {
                // if the killer died, they would still appear correctly here
                var role = killer.GetModifierOfType<ICachedRole>()?.CachedRole
                    ?? killer.GetRoleWhenAlive();

                text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodyKillerRole").Replace("<role>",
                    MiscUtils.GetReliableHyperlinkText(role));
            }

            else if (killer.IsNeutral())
            {
                text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodyKillerNeutral");
            }

            else if (killer.IsCrewmate())
            {
                text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodyKillerCrewmate");
            }
            else
            {
                text = MiraLocaleManager.Get("TownOfUsMira.Role.ForensicBodyKillerImpostor");
            }
        }

        text = text.Replace("<time>", Math.Round(br.KillAge / 1000).ToString(TownOfUsPlugin.Culture));

        return text;
    }
}