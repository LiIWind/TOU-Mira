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
    /// <summary>The default recipe; the role options can change each one.</summary>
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
        return CanAfford(have, Cost(potion));
    }

    public static bool CanAfford(AlchemistIngredients have, AlchemistIngredients cost)
    {
        return have.Catalyst >= cost.Catalyst && have.Decay >= cost.Decay && have.Essence >= cost.Essence;
    }

    public static AlchemistIngredients Pay(AlchemistIngredients have, AlchemistPotion potion)
    {
        if (!CanAfford(have, potion))
        {
            throw new InvalidOperationException($"Not enough ingredients for {potion}.");
        }

        return Pay(have, Cost(potion));
    }

    public static AlchemistIngredients Pay(AlchemistIngredients have, AlchemistIngredients cost)
    {
        if (!CanAfford(have, cost))
        {
            throw new InvalidOperationException("Not enough ingredients.");
        }

        return new AlchemistIngredients(have.Catalyst - cost.Catalyst, have.Decay - cost.Decay,
            have.Essence - cost.Essence);
    }

    public static AlchemistPotion Next(AlchemistPotion potion)
    {
        return potion == AlchemistPotion.Death ? AlchemistPotion.Shield : potion + 1;
    }
}
