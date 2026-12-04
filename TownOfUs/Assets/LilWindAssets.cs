using UnityEngine;

namespace TownOfUs.Assets;

/// <summary>
/// Icons for the roles added in Lil Wind. All files are 256x256.
/// </summary>
public static class LilWindAssets
{
    private const string Path = "TownOfUs.Resources.LilWind";

    // Role icons are shown at 1x1 world units, the same as the other role icons.
    private const float IconPpu = 256f;

    // Ability buttons are shown at about the size of the game's own buttons.
    private const float ButtonPpu = 256f / 1.15f;

    private static LoadableAsset<Sprite> Icon(string name) =>
        new LoadableResourceAsset($"{Path}.{name}.png", TownOfUsPlugin.TouAssembly, IconPpu);

    private static LoadableAsset<Sprite> Button(string name) =>
        new LoadableResourceAsset($"{Path}.{name}.png", TownOfUsPlugin.TouAssembly, ButtonPpu);

    public static LoadableAsset<Sprite> AlertIcon { get; } = Icon("AlertIcon");
    public static LoadableAsset<Sprite> DealerIcon { get; } = Icon("DealerIcon");
    public static LoadableAsset<Sprite> RouletteIcon { get; } = Icon("RouletteIcon");
    public static LoadableAsset<Sprite> IcenbergIcon { get; } = Icon("IcenbergIcon");
    public static LoadableAsset<Sprite> KamikazeIcon { get; } = Icon("KamikazeIcon");

    public static LoadableAsset<Sprite> AlertSendButton { get; } = Button("AlertSendButton");
    public static LoadableAsset<Sprite> RoulettePullButton { get; } = Button("RoulettePullButton");
    public static LoadableAsset<Sprite> IcenbergKillButton { get; } = Button("IcenbergKillButton");
    public static LoadableAsset<Sprite> IcenbergFreezeButton { get; } = Button("IcenbergFreezeButton");
    public static LoadableAsset<Sprite> IcenbergBlizzardButton { get; } = Button("IcenbergBlizzardButton");
    public static LoadableAsset<Sprite> KamikazeDetonateButton { get; } = Button("KamikazeDetonateButton");

    private static LoadableAsset<AudioClip> Sound(string name) =>
        new LoadableAudioResourceAsset($"{Path}.Sounds.{name}.wav", TownOfUsPlugin.TouAssembly);

    public static LoadableAsset<AudioClip> AlertIntroSound { get; } = Sound("AlertIntro");
    public static LoadableAsset<AudioClip> AlertSendSound { get; } = Sound("AlertSend");
    public static LoadableAsset<AudioClip> DealerIntroSound { get; } = Sound("DealerIntro");
    public static LoadableAsset<AudioClip> RouletteSpinSound { get; } = Sound("RouletteSpin");
    public static LoadableAsset<AudioClip> IcenbergIntroSound { get; } = Sound("IcenbergIntro");
    public static LoadableAsset<AudioClip> IcenbergFreezeSound { get; } = Sound("IcenbergFreeze");
    public static LoadableAsset<AudioClip> IcenbergBlizzardSound { get; } = Sound("IcenbergBlizzard");
    public static LoadableAsset<AudioClip> KamikazeIntroSound { get; } = Sound("KamikazeIntro");
}
