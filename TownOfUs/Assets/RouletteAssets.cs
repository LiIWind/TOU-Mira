using UnityEngine;

namespace TownOfUs.Assets;

/// <summary>
/// Art of the Russian Roulette's cylinder. The pixels per unit set the size of each sprite in the overlay.
/// </summary>
public static class RouletteAssets
{
    /// <summary>
    /// Width of the square cylinder sprite in world units.
    /// </summary>
    public const float CylinderSize = 3.1f;

    private const string Path = $"{TouAssets.ShortPath}.Roulette";

    public static LoadableAsset<Sprite> Cylinder { get; } =
        new LoadableResourceAsset($"{Path}.Cylinder.png", TownOfUsPlugin.TouAssembly, 600f / CylinderSize);

    public static LoadableAsset<Sprite> BulletKill { get; } =
        new LoadableResourceAsset($"{Path}.BulletKill.png", TownOfUsPlugin.TouAssembly, 256f / 0.77f);

    public static LoadableAsset<Sprite> BulletSuicide { get; } =
        new LoadableResourceAsset($"{Path}.BulletSuicide.png", TownOfUsPlugin.TouAssembly, 256f / 0.77f);

    public static LoadableAsset<Sprite> LandingArrow { get; } =
        new LoadableResourceAsset($"{Path}.LandingArrow.png", TownOfUsPlugin.TouAssembly, 256f / 0.7f);
}
