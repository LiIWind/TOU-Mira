namespace TownOfUs.Modules.LilWindRoles;

/// <summary>
/// The team a Schrödinger's Cat plays for. <see cref="Solo"/> is the team of one particular player
/// (a neutral killer, an evil crewmate or an evil neutral), kept by player id.
/// </summary>
public enum CatTeam
{
    None,
    Crew,
    Impostor,
    Solo,
}

public enum CatAttackOutcome
{
    IgnoredAlly,
    Transform,
    Die,
}

/// <summary>
/// The Cat's rules without any game types, so they can be tested outside the game.
/// </summary>
public static class SchrodingerCatRules
{
    public const byte NoAlly = 255;

    public static CatTeam TeamOf(bool isImpostorAligned, bool isTrueCrew)
    {
        if (isImpostorAligned)
        {
            return CatTeam.Impostor;
        }

        return isTrueCrew ? CatTeam.Crew : CatTeam.Solo;
    }

    public static bool IsAlly(CatTeam team, byte allyId, CatTeam attackerTeam, byte attackerId)
    {
        return team switch
        {
            CatTeam.Crew or CatTeam.Impostor => attackerTeam == team,
            CatTeam.Solo => attackerTeam == CatTeam.Solo && attackerId == allyId,
            _ => false,
        };
    }

    /// <summary>
    /// An attack from the Cat's own team never hurts it, even with no transformations left.
    /// </summary>
    public static CatAttackOutcome Resolve(int transformsLeft, CatTeam team, byte allyId, CatTeam attackerTeam,
        byte attackerId)
    {
        if (IsAlly(team, allyId, attackerTeam, attackerId))
        {
            return CatAttackOutcome.IgnoredAlly;
        }

        return transformsLeft > 0 ? CatAttackOutcome.Transform : CatAttackOutcome.Die;
    }

    /// <summary>
    /// Whether the Cat wins. Without a team it must survive; on the crew or impostor side it wins whenever
    /// that side wins, whoever turned it; a Cat that joined a neutral killer wins with that one player.
    /// </summary>
    public static bool Wins(CatTeam team, bool catAlive, bool teamWon, bool allyWon)
    {
        return team switch
        {
            CatTeam.None => catAlive,
            CatTeam.Solo => allyWon,
            _ => teamWon,
        };
    }
}
