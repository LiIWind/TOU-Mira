using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class SchrodingerCatOptions : AbstractRoleOptionGroup<SchrodingerCatRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCat", "Schrödinger's Cat");

    // Not "Transforms": the config file keeps values by property name, and the old key still holds the old default 2.
    [ModdedNumberOption("TouOptionSchrodingerCatTransforms", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float TransformCount { get; set; } = 1f;
}
