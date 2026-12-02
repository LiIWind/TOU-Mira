using System.Text;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Patches.Stubs;
using MiraAPI.Roles;
using Reactor.Utilities.Extensions;
using TownOfUs.Modules;
using UnityEngine;

namespace TownOfUs.Roles.Crewmate;

public sealed class CartographerRole(IntPtr cppPtr) : CrewmateRole(cppPtr), ITownOfUsRole, IWikiDiscoverable, IDoomable
{
    [HideFromIl2Cpp] public List<CartographerMarker> Markers { get; } = [];

    public DoomableType DoomHintType => DoomableType.Insight;
    public string IdPart => "Cartographer";

    public string GetAdvancedDescription()
    {
        return MiraLocaleManager.Get($"TownOfUsMira.Role.{IdPart}.WikiDescription") +
               MiscUtils.AppendOptionsText(GetType());
    }

    public Color RoleColor => TownOfUsColors.Cartographer;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;
    public RoleAlignment RoleAlignment => RoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        IconTmp = TmpSpriteUtils.CreateSpriteAsset(TouRoleIcons.Tracker, "TouMira.Role.Crewmate.Cartographer", 1.45f),
        Icon = TouRoleIcons.Tracker,
        OptionsScreenshot = TouBanners.PlaceholderRoleBanner,
        IntroSound = TouAudio.SpyIntroSound
    };

    [HideFromIl2Cpp]
    public List<AdvancedWikiAbilityDescription> WikiAbilities { get; } =
    [
        new(MiraLocaleManager.Get("TownOfUsMira.Role.CartographerPlaceMarker", "Mark"),
            MiraLocaleManager.Get("MiraApi.AbilityType.Basic"),
            MiraLocaleManager.Get("TownOfUsMira.Role.CartographerPlaceMarker.WikiDescription"),
            TouCrewAssets.TrapSprite)
    ];

    public void LobbyStart()
    {
        ClearMarkers();
    }

    public override void Deinitialize(PlayerControl targetPlayer)
    {
        RoleBehaviourStubs.Deinitialize(this, targetPlayer);
        ClearMarkers();
    }

    public void AddMarker(Vector3 position)
    {
        Markers.Add(new CartographerMarker(Player, position));
    }

    public void Report()
    {
        if (!Player.AmOwner)
        {
            return;
        }

        var title = $"<color=#{RoleColor.ToHtmlStringRGBA()}>{MiraLocaleManager.Get("TownOfUsMira.Role.CartographerReportTitle")}</color>";
        var report = new StringBuilder();

        for (var index = 0; index < Markers.Count; index++)
        {
            var entries = Markers[index].Entries;
            var players = entries.Count == 0
                ? MiraLocaleManager.Get("TownOfUsMira.Role.CartographerNoEntries")
                : string.Join(" → ", entries.Select(entry => entry.PlayerName));

            report.AppendLine(TownOfUsPlugin.Culture, $"{MiraLocaleManager.Get("TownOfUsMira.Role.CartographerMarkerLabel")} {index + 1}: {players}");
        }

        if (report.Length == 0)
        {
            report.Append(MiraLocaleManager.Get("TownOfUsMira.Role.CartographerNoMarkers"));
        }

        MiscUtils.AddFakeChat(Player.Data, title, report.ToString().TrimEnd(), false, true);
    }

    public void ClearMarkers()
    {
        Markers.ForEach(marker => marker.Dispose());
        Markers.Clear();
    }
}
