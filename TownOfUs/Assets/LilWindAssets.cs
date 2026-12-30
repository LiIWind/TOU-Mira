using UnityEngine;

namespace TownOfUs.Assets;

/// <summary>
/// Icons, effects and sounds for the roles added in Lil Wind.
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
    public static LoadableAsset<Sprite> FalconIcon { get; } = Icon("Falcon");
    public static LoadableAsset<Sprite> NoclipIcon { get; } = Icon("Noclip");

    public static LoadableAsset<Sprite> AlertSendButton { get; } = Button("AlertSendButton");
    public static LoadableAsset<Sprite> RoulettePullButton { get; } = Button("RoulettePullButton");
    public static LoadableAsset<Sprite> IcenbergKillButton { get; } = Button("IcenbergKillButton");
    public static LoadableAsset<Sprite> IcenbergFreezeButton { get; } = Button("IcenbergFreezeButton");
    public static LoadableAsset<Sprite> IcenbergBlizzardButton { get; } = Button("IcenbergBlizzardButton");
    public static LoadableAsset<Sprite> KamikazeDetonateButton { get; } = Button("KamikazeDetonateButton");
    public static LoadableAsset<Sprite> FalconWingmanButton { get; } = Button("Falcon");
    public static LoadableAsset<Sprite> NoclipButton { get; } = Button("Noclip");

    private static LoadableAsset<Sprite> KillButton(string role) =>
        new LoadableResourceAsset($"{Path}.Kill.{role}KillButton.png", TownOfUsPlugin.TouAssembly, ButtonPpu);

    public static LoadableAsset<Sprite> ScavengerKillButton { get; } = KillButton("Scavenger");
    public static LoadableAsset<Sprite> WarlockKillButton { get; } = KillButton("Warlock");
    public static LoadableAsset<Sprite> HerbalistKillButton { get; } = KillButton("Herbalist");
    public static LoadableAsset<Sprite> PuppeteerKillButton { get; } = KillButton("Puppeteer");

    /// <summary>
    /// Kill buttons for the impostor roles that use the game's own kill button, by role name.
    /// </summary>
    public static IReadOnlyDictionary<string, LoadableAsset<Sprite>> VanillaKillButtons { get; } =
        new[]
        {
            "Eclipsal", "Escapist", "Grenadier", "Morphling", "Swooper", "Venerer", "Ambusher", "Bomber",
            "Kamikaze", "Ambassador", "Spellslinger", "Traitor", "Blackmailer", "Bootlegger", "Hypnotist",
            "Janitor", "Miner", "Undertaker", "Sniper", "Ninja", "Portalmaster", "SoloImpostor",
        }.ToDictionary(x => x + "Role", KillButton);

    // Roles added in Lil Wind 1.2.0.
    public static LoadableAsset<Sprite> SchrodingerCatIcon { get; } = Icon("SchrodingerCatIcon");
    public static LoadableAsset<Sprite> ManipulatorIcon { get; } = Icon("ManipulatorIcon");
    public static LoadableAsset<Sprite> PelicanIcon { get; } = Icon("PelicanIcon");
    public static LoadableAsset<Sprite> SniperIcon { get; } = Icon("SniperIcon");
    public static LoadableAsset<Sprite> AlchemistIcon { get; } = Icon("AlchemistIcon");
    public static LoadableAsset<Sprite> AlchemistShieldIcon { get; } = Icon("AlchemistShieldIcon");
    public static LoadableAsset<Sprite> AlchemistShieldButton { get; } = Button("AlchemistShieldIcon");
    internal static LoadableAsset<Sprite> AlchemistShieldFrames { get; } =
        new LoadableResourceAsset($"{Path}.AlchemistShieldFrames.png", TownOfUsPlugin.TouAssembly);
    public static LoadableAsset<Sprite> ManipulateButton { get; } = Button("ManipulateButton");
    public static LoadableAsset<Sprite> ManipulatedKillButton { get; } = Button("ManipulatedKillButton");
    public static LoadableAsset<Sprite> PelicanSwallowButton { get; } = Button("PelicanSwallowButton");
    public static LoadableAsset<Sprite> SniperAimButton { get; } = Button("SniperAimButton");
    public static LoadableAsset<Sprite> AlchemistBrewButton { get; } = Button("AlchemistBrewButton");
    public static LoadableAsset<Sprite> AlchemistSwapButton { get; } = Button("AlchemistSwapButton");
    public static LoadableAsset<Sprite> AlchemistCollectButton { get; } = Button("AlchemistCollectButton");

    public static LoadableAsset<Sprite> NinjaIcon { get; } = Icon("NinjaIcon");
    public static LoadableAsset<Sprite> NinjaMarkButton { get; } = Button("NinjaMarkButton");
    public static LoadableAsset<Sprite> NinjaStrikeButton { get; } = Button("NinjaStrikeButton");

    public static LoadableAsset<Sprite> SoloImpostorIcon { get; } = Icon("SoloImpostorIcon");
    public static LoadableAsset<Sprite> SoloImpostorBetrayButton { get; } = Button("SoloImpostorBetrayButton");

    public static LoadableAsset<Sprite> ChronologistIcon { get; } = Icon("ChronologistIcon");
    public static LoadableAsset<Sprite> ChronologistKillFlash { get; } = Button("ChronologistKillFlash");
    public static LoadableAsset<Sprite> ChronologistReplayButton { get; } = Button("ChronologistReplayButton");
    public static LoadableAsset<Sprite> ChronologistViewing { get; } = Button("ChronologistViewing");
    public static LoadableAsset<Sprite> JudgeActive { get; } = Button("JudgeActive");
    public static LoadableAsset<Sprite> JudgeIcon { get; } = Icon("JudgeIcon");
    public static LoadableAsset<Sprite> JudgeInactive { get; } = Button("JudgeInactive");
    public static LoadableAsset<Sprite> JudgeRunoffButton { get; } = Button("JudgeRunoffButton");
    public static LoadableAsset<Sprite> LooperIcon { get; } = Icon("LooperIcon");
    public static LoadableAsset<Sprite> LooperReturnButton { get; } = Button("LooperReturnButton");
    public static LoadableAsset<Sprite> LooperSaveButton { get; } = Button("LooperSaveButton");
    public static LoadableAsset<Sprite> PortalmasterIcon { get; } = Icon("PortalmasterIcon");
    public static LoadableAsset<Sprite> PortalPlaceAButton { get; } = Button("PortalPlaceAButton");
    public static LoadableAsset<Sprite> PortalPlaceBButton { get; } = Button("PortalPlaceBButton");
    public static LoadableAsset<Sprite> LooperKillButton { get; } = KillButton("Looper");

    public static LoadableAsset<AudioClip> ChronologistEndSound { get; } = Sound("ChronologistEnd");
    public static LoadableAsset<AudioClip> ChronologistIntroSound { get; } = Sound("ChronologistIntro");
    public static LoadableAsset<AudioClip> ChronologistReplaySound { get; } = Sound("ChronologistReplay");
    public static LoadableAsset<AudioClip> JudgeIntroSound { get; } = Sound("JudgeIntro");
    public static LoadableAsset<AudioClip> JudgeRunoffSound { get; } = Sound("JudgeRunoff");
    public static LoadableAsset<AudioClip> JudgeSelectSound { get; } = Sound("JudgeSelect");
    public static LoadableAsset<AudioClip> LooperIntroSound { get; } = Sound("LooperIntro");
    public static LoadableAsset<AudioClip> LooperReturnSound { get; } = Sound("LooperReturn");
    public static LoadableAsset<AudioClip> LooperSaveSound { get; } = Sound("LooperSave");
    public static LoadableAsset<AudioClip> PortalmasterIntroSound { get; } = Sound("PortalmasterIntro");
    public static LoadableAsset<AudioClip> PortalPlaceASound { get; } = Sound("PortalPlaceA");
    public static LoadableAsset<AudioClip> PortalPlaceBSound { get; } = Sound("PortalPlaceB");
    public static LoadableAsset<AudioClip> PortalTravelSound { get; } = Sound("PortalTravel");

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
    public static LoadableAsset<AudioClip> FalconSound { get; } = Sound("Falcon");

    // Roles added in Lil Wind 1.2.0.
    public static LoadableAsset<AudioClip> SchrodingerCatIntroSound { get; } = Sound("SchrodingerCatIntro");
    public static LoadableAsset<AudioClip> SchrodingerCatTransformSound { get; } = Sound("SchrodingerCatTransform");
    public static LoadableAsset<AudioClip> ManipulatorIntroSound { get; } = Sound("ManipulatorIntro");
    public static LoadableAsset<AudioClip> ManipulatorManipulateSound { get; } = Sound("ManipulatorManipulate");
    public static LoadableAsset<AudioClip> ManipulatedAlarmSound { get; } = Sound("ManipulatedAlarm");
    public static LoadableAsset<AudioClip> PelicanIntroSound { get; } = Sound("PelicanIntro");
    public static LoadableAsset<AudioClip> PelicanSwallowSound { get; } = Sound("PelicanSwallow");
    public static LoadableAsset<AudioClip> PelicanReleaseSound { get; } = Sound("PelicanRelease");
    public static LoadableAsset<AudioClip> SniperIntroSound { get; } = Sound("SniperIntro");
    public static LoadableAsset<AudioClip> SniperAimSound { get; } = Sound("SniperAim");
    public static LoadableAsset<AudioClip> SniperShotSound { get; } = Sound("SniperShot");
    public static LoadableAsset<AudioClip> NinjaSound { get; } = Sound("NinjaLowTaper");
    public static LoadableAsset<AudioClip> AlchemistIntroSound { get; } = Sound("AlchemistIntro");
    public static LoadableAsset<AudioClip> AlchemistCollectSound { get; } = Sound("AlchemistCollect");
    public static LoadableAsset<AudioClip> AlchemistSwapSound { get; } = Sound("AlchemistSwap");
    public static LoadableAsset<AudioClip> AlchemistBrewSound { get; } = Sound("AlchemistBrew");
}
