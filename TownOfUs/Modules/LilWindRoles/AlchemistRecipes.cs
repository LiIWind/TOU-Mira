namespace TownOfUs.Modules.LilWindRoles;

public enum AlchemistPotion
{
    Shield,
    Sight,
    Warp,
    Death,
}

/// <summary>Catalyst comes from tasks, Decay from bodies, Essence from fixing sabotages.</summary>
public readonly record struct AlchemistIngredients(int Catalyst, int Decay, int Essence);

/// <summary>The Alchemist's recipes without any game types, so they can be tested outside the game.</summary>
public static class AlchemistRecipes
{
    public static AlchemistIngredients Cost(AlchemistPotion potion)
    {
        return potion switch
        {
            AlchemistPotion.Shield => new AlchemistIngredients(2, 0, 0),
            AlchemistPotion.Sight => new AlchemistIngredients(1, 0, 1),
            AlchemistPotion.Warp => new AlchemistIngredients(0, 1, 1),
            AlchemistPotion.Death => new AlchemistIngredients(1, 1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(potion), potion, null),
        };
    }

    public static bool CanAfford(AlchemistIngredients have, AlchemistPotion potion)
    {
        var cost = Cost(potion);
        return have.Catalyst >= cost.Catalyst && have.Decay >= cost.Decay && have.Essence >= cost.Essence;
    }

    public static AlchemistIngredients Pay(AlchemistIngredients have, AlchemistPotion potion)
    {
        if (!CanAfford(have, potion))
        {
            throw new InvalidOperationException($"Not enough ingredients for {potion}.");
        }

        var cost = Cost(potion);
        return new AlchemistIngredients(have.Catalyst - cost.Catalyst, have.Decay - cost.Decay,
            have.Essence - cost.Essence);
    }

    public static AlchemistPotion Next(AlchemistPotion potion)
    {
        return potion == AlchemistPotion.Death ? AlchemistPotion.Shield : potion + 1;
    }
}
