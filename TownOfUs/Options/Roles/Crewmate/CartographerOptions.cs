using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class CartographerOptions : AbstractRoleOptionGroup<CartographerRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Cartographer", "Cartographer");

    [ModdedNumberOption("TouOptionCartographerMarkerCooldown", 5f, 60f, 1f, MiraNumberSuffixes.Seconds)]
    public float MarkerCooldown { get; set; } = 20f;

    [ModdedNumberOption("TouOptionCartographerMarkersPerRound", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float MarkersPerRound { get; set; } = 2f;

    [ModdedNumberOption("TouOptionCartographerMarkerRadius", 0.5f, 3f, 0.25f, MiraNumberSuffixes.None, "0.00")]
    public float MarkerRadius { get; set; } = 1.5f;

    [ModdedNumberOption("TouOptionCartographerEntriesPerMarker", 1f, 8f, 1f, MiraNumberSuffixes.None, "0")]
    public float EntriesPerMarker { get; set; } = 4f;
}
