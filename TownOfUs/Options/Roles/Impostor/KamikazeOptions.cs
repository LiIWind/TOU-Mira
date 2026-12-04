using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Impostor;

namespace TownOfUs.Options.Roles.Impostor;

public sealed class KamikazeOptions : AbstractRoleOptionGroup<KamikazeRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Kamikaze", "Kamikaze");

    [ModdedNumberOption("TouOptionKamikazeDetonateCooldown", 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float DetonateCooldown { get; set; } = 10f;

    [ModdedNumberOption("TouOptionKamikazeDetonateRadius", 0.05f, 1f, 0.05f, MiraNumberSuffixes.Distance, "0.00")]
    public float DetonateRadius { get; set; } = 0.15f;

    [ModdedNumberOption("TouOptionKamikazeMaxKills", 1f, 15f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxKills { get; set; } = 5f;

    [ModdedToggleOption("TouOptionKamikazeCanVent")]
    public bool CanVent { get; set; } = true;
}
