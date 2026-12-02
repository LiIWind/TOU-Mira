using UnityEngine;

namespace TownOfUs.Assets;

/// <summary>
/// Art of the Dealer's tablet and wheel. The pixels per unit set the size of each sprite.
/// </summary>
public static class DealerAssets
{
    /// <summary>
    /// Outer width of the wooden rim in world units.
    /// </summary>
    public const float RimSize = 3.85f;

    private const string Path = $"{TouAssets.ShortPath}.Dealer";

    public static LoadableAsset<Sprite> Tablet { get; } =
        new LoadableResourceAsset($"{Path}.Tablet.png", TownOfUsPlugin.TouAssembly, 150f);

    public static LoadableAsset<Sprite> Board { get; } =
        new LoadableResourceAsset($"{Path}.Board.png", TownOfUsPlugin.TouAssembly, 1000f / 5.7f);

    public static LoadableAsset<Sprite> Rim { get; } =
        new LoadableResourceAsset($"{Path}.Rim.png", TownOfUsPlugin.TouAssembly, 760f / RimSize);

    /// <summary>
    /// Gets the wooden centre, one unit wide.
    /// </summary>
    public static LoadableAsset<Sprite> Center { get; } =
        new LoadableResourceAsset($"{Path}.Center.png", TownOfUsPlugin.TouAssembly, 420f);

    /// <summary>
    /// Gets the ball, one unit wide.
    /// </summary>
    public static LoadableAsset<Sprite> Ball { get; } =
        new LoadableResourceAsset($"{Path}.Ball.png", TownOfUsPlugin.TouAssembly, 128f);

    /// <summary>
    /// Gets a casino chip, one unit wide.
    /// </summary>
    public static LoadableAsset<Sprite> Chip { get; } =
        new LoadableResourceAsset($"{Path}.Chip.png", TownOfUsPlugin.TouAssembly, 160f);
}
