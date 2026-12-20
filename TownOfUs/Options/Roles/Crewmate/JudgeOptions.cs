using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using TownOfUs.Roles.Crewmate;

namespace TownOfUs.Options.Roles.Crewmate;

public sealed class JudgeOptions : AbstractRoleOptionGroup<LilWindJudgeRole>
{
    public override string GroupName => MiraLocaleManager.Get("TownOfUsMira.Role.Judge", "Judge");


    [ModdedNumberOption("TouOptionJudgeDefenseDuration", 5f, 30f, 5f, MiraNumberSuffixes.Seconds)]
    public float DefenseDuration { get; set; } = 15f;

    [ModdedNumberOption("TouOptionJudgeVoteDuration", 10f, 60f, 5f, MiraNumberSuffixes.Seconds)]
    public float VoteDuration { get; set; } = 30f;
}