using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class AlertOptions : AbstractRoleOptionGroup<AlertRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Alert", "Alert");

    [ModdedNumberOption("TouOptionAlertMaxCharacters", 10f, 40f, 5f, MiraNumberSuffixes.None, "0")]
    public float MaxCharacters { get; set; } = 20f;

    [ModdedNumberOption("TouOptionAlertDuration", 3f, 15f, 1f, MiraNumberSuffixes.Seconds, "0")]
    public float AlertDuration { get; set; } = 6f;
}
