using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Neutral;

namespace TownOfUs.Options.Roles.Neutral;

public sealed class DealerOptions : AbstractRoleOptionGroup<DealerRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Dealer", "Dealer");

    [ModdedNumberOption("TouOptionDealerVictimsToWin", 1f, 5f, 1f, MiraNumberSuffixes.None, "0")]
    public float VictimsToWin { get; set; } = 3f;

    [ModdedToggleOption("TouOptionDealerSharesWinAfterVictim")]
    public bool SharesWinAfterVictim { get; set; } = true;

    [ModdedNumberOption("TouOptionDealerBetsPerMeeting", 1f, 3f, 1f, MiraNumberSuffixes.None, "0")]
    public float BetsPerMeeting { get; set; } = 1f;

    [ModdedNumberOption("TouOptionDealerTotalBetsPerGame", 0f, 10f, 1f, MiraNumberSuffixes.None, "0")]
    public float TotalBetsPerGame { get; set; } = 0f;

    [ModdedNumberOption("TouOptionDealerChoiceTimeout", 5f, 30f, 1f, MiraNumberSuffixes.Seconds)]
    public float ChoiceTimeout { get; set; } = 15f;

    [ModdedToggleOption("TouOptionDealerGreenBetEnabled")]
    public bool GreenBetEnabled { get; set; } = true;

    [ModdedToggleOption("TouOptionDealerCanBetOnSamePlayerTwiceInARow")]
    public bool CanBetOnSamePlayerTwiceInARow { get; set; } = false;
}
