using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class AnarchistOptions : AbstractRoleOptionGroup<AnarchistRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Anarchist", "Anarchist");

    [ModdedNumberOption("TouOptionAnarchistSabotageSecondsToWin", 30f, 300f, 10f, MiraNumberSuffixes.Seconds)]
    public float SabotageSecondsToWin { get; set; } = 90f;

    [ModdedNumberOption("TouOptionAnarchistDisruptCooldown", 10f, 90f, 5f, MiraNumberSuffixes.Seconds)]
    public float DisruptCooldown { get; set; } = 30f;

    [ModdedNumberOption("TouOptionAnarchistDisruptUsesPerGame", 0f, 10f, 1f, MiraNumberSuffixes.None, "0")]
    public float DisruptUsesPerGame { get; set; } = 3f;

    [ModdedEnumOption<AnarchistSabotageType>("TouOptionAnarchistDisruptSabotageType",
        ["TouOptionAnarchistDisruptSabotageTypeEnumLights", "TouOptionAnarchistDisruptSabotageTypeEnumComms", "TouOptionAnarchistDisruptSabotageTypeEnumBoth"])]
    public AnarchistSabotageType DisruptSabotageType { get; set; } = AnarchistSabotageType.Both;

    [ModdedToggleOption("TouOptionAnarchistDoorsCountTowardProgress")]
    public bool DoorsCountTowardProgress { get; set; } = false;

    [ModdedToggleOption("TouOptionAnarchistCanVent")]
    public bool CanVent { get; set; } = false;

    [ModdedToggleOption("TouOptionAnarchistProgressVisibleToDead")]
    public bool ProgressVisibleToDead { get; set; } = false;
}

public enum AnarchistSabotageType
{
    Lights,
    Comms,
    Both
}
