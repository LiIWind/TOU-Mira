using Random = UnityEngine.Random;

namespace TownOfUs.Modules;

public enum DealerColor : byte
{
    Red,
    Black,
    Green
}

/// <summary>
/// A standard European roulette wheel: 18 red and 18 black pockets and a single green zero.
/// </summary>
public static class DealerWheel
{
    private static readonly int[] Numbers =
    [
        0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10,
        5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26
    ];

    public static int PocketCount => Numbers.Length;

    /// <summary>
    /// Gets the number in a pocket. Pockets are counted clockwise from the zero.
    /// </summary>
    public static int GetNumber(int pocket) => Numbers[pocket];

    /// <summary>
    /// Gets the colour of a pocket. Around the real wheel, red and black alternate after the zero.
    /// </summary>
    public static DealerColor GetColor(int pocket)
    {
        if (pocket == 0)
        {
            return DealerColor.Green;
        }

        return pocket % 2 == 1 ? DealerColor.Red : DealerColor.Black;
    }

    public static byte Spin() => (byte)Random.RandomRangeInt(0, Numbers.Length);

    /// <summary>
    /// The choice for a player who does not choose. Never green.
    /// </summary>
    public static DealerColor GetRandomChoice() => Random.value < 0.5f ? DealerColor.Red : DealerColor.Black;
}
