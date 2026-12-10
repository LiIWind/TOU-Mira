using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class SchrodingerCatOptions : AbstractRoleOptionGroup<SchrodingerCatRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.SchrodingerCat", "Schrödinger's Cat");

    [ModdedNumberOption("TouOptionSchrodingerCatTransforms", 1f, 5f, 1f)]
    public float Transforms { get; set; } = 2f;
}
