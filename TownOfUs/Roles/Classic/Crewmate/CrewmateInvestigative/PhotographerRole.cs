using System.Text;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.GameOptions;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Utilities.Extensions;
using TownOfUs.Modules;
using TownOfUs.Options.Roles.Crewmate;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class PhotographerRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    [HideFromIl2Cpp] public List<PhotographerPhoto> Photos { get; } = [];

    public DoomableType DoomHintType => DoomableType.Insight;
    public string IdPart => "Photographer";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Photographer;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Tracker, "TouMira.Role.Crewmate.Photographer", 1.45f),
        Icon = TouRoleIcons.Tracker,
        OptionsScreenshot = TouBanners.PlaceholderRoleBanner,
        IntroSound = TouAudio.SpyIntroSound
    };

    public void LobbyStart()
    {
        ClearPhotos();
        PhotographerMapOverlay.Clear();
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        ClearPhotos();
    }

    public void ClearPhotos()
    {
        Photos.Clear();

        // The overlay belongs to the local player: another Photographer's teardown must not touch it.
        if (Player && Player.AmOwner)
        {
            PhotographerMapOverlay.Clear();
        }
    }

    [HideFromIl2Cpp]
    public void AddPhoto(PhotographerPhoto photo)
    {
        Photos.Add(photo);
    }

    public void Report()
    {
        if (!Player.AmOwner)
        {
            return;
        }

        var options = OptionGroupSingleton<PhotographerOptions>.Instance;
        var title = $"<color=#{RoleColor.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerReportTitle")}</color>";
        var report = new StringBuilder();
        var photoLabel = MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerPhotoLabel");
        var bodyLabel = MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerBodyLabel");

        for (var index = 0; index < Photos.Count; index++)
        {
            var photo = Photos[index];
            var details = new List<string>();

            if (options.ShowRoomName && photo.Room.HasValue)
            {
                details.Add(TranslationController.Instance.GetString(photo.Room.Value));
            }

            if (options.ShowTimeBeforeMeeting)
            {
                var seconds = Mathf.Max(0, Mathf.RoundToInt(Time.time - photo.TakenAt));
                details.Add(string.Format(TownOfUsPlugin.Culture,
                    MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerSecondsBefore"), seconds));
            }

            var names = photo.Subjects.Count == 0
                ? MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerNoSubjects")
                : string.Join(", ", photo.Subjects.Select(subject =>
                    subject.IsBody ? $"{subject.DisplayedName} {bodyLabel}" : subject.DisplayedName));

            var prefix = details.Count == 0 ? string.Empty : $" — {string.Join(", ", details)}";
            report.AppendLine(TownOfUsPlugin.Culture, $"{photoLabel} {index + 1}{prefix}: {names}");
        }

        if (report.Length == 0)
        {
            report.Append(MiraLocaleManager.Get("TownOfUsMira.Role.PhotographerNoPhotos"));
        }

        MiscUtils.AddFakeChat(Player.Data, title, report.ToString().TrimEnd(), false, true);
    }
}
