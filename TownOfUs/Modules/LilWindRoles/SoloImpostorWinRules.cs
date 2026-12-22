namespace TownOfUs.Modules.LilWindRoles;

internal static class SoloImpostorWinRules
{
    internal enum Result { Continue, Crew, Impostors, Solo }

    // The solo player is an opponent of the ordinary impostors, including at parity.
    internal static Result Evaluate(int opponents, int impostors, bool soloAlive, bool sabotage = false)
    {
        if (sabotage)
        {
            return soloAlive && impostors == 0 ? Result.Solo : Result.Impostors;
        }

        if (soloAlive && opponents + impostors <= 2)
        {
            return Result.Solo;
        }

        if (impostors == 0)
        {
            return soloAlive ? Result.Continue : Result.Crew;
        }

        return impostors >= opponents ? Result.Impostors : Result.Continue;
    }
}
