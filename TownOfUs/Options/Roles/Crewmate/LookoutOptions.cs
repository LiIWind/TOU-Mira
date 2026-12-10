using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class LookoutOptions : AbstractRoleOptionGroup<LookoutRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Lookout", "Lookout");

    [ModdedNumberOption("TouOptionLookoutWatchCooldown", 1f, 30f, 1f, MiraNumberSuffixes.Seconds)]
    public float WatchCooldown { get; set; } = 20f;

    [ModdedNumberOption("TouOptionLookoutViewCooldown", 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds)]
    public float ViewCooldown { get; set; } = 25f;

    [ModdedNumberOption("TouOptionLookoutViewDuration", 2f, 15f, 1f, MiraNumberSuffixes.Seconds)]
    public float ViewDuration { get; set; } = 5f;

    // The meeting interaction list was replaced by the live view; kept hidden so old presets still load.
    public ModdedEnumOption<LookoutView> WatchType { get; } = new("TouOptionLookoutFeedbackReveals", LookoutView.Players)
    {
        Visible = () => false
    };

    [ModdedNumberOption("TouOptionLookoutMaxWatches", 1f, 15f, 1f, MiraNumberSuffixes.None, "0")]
    public float MaxWatches { get; set; } = 5;

    public ModdedToggleOption LookoutSeesIndirectAttacks { get; } = new("TouOptionLookoutSeesIndirectAttacks", false)
    {
        Visible = () => false
    };

    [ModdedToggleOption("TouOptionLookoutLoResetOnNewRound")]
    public bool LoResetOnNewRound { get; set; } = true;

    public ModdedToggleOption TaskUses { get; } = new("TouOptionLookoutTaskUses", false)
    {
        Visible = () => !OptionGroupSingleton<LookoutOptions>.Instance.LoResetOnNewRound
    };
}

public enum LookoutView
{
    Roles,
    Players
}