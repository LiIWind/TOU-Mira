using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class PhotographerOptions : AbstractRoleOptionGroup<PhotographerRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Photographer", "Photographer");

    [ModdedNumberOption("TouOptionPhotographerSnapCooldown", 10f, 60f, 1f, MiraNumberSuffixes.Seconds)]
    public float SnapCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionPhotographerPhotosPerRound", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float PhotosPerRound { get; set; } = 2f;

    [ModdedToggleOption("TouOptionPhotographerIncludeDeadBodies")]
    public bool IncludeDeadBodies { get; set; } = true;

    [ModdedToggleOption("TouOptionPhotographerShowRoomName")]
    public bool ShowRoomName { get; set; } = true;

    [ModdedToggleOption("TouOptionPhotographerShowTimeBeforeMeeting")]
    public bool ShowTimeBeforeMeeting { get; set; } = true;

    [ModdedToggleOption("TouOptionPhotographerShowMiniMap")]
    public bool ShowMiniMap { get; set; } = true;
}
