using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace TouMiraUpdater;

[BepInPlugin(Id, "Town of Us Mira Updater", "1.0.0")]
[BepInProcess("Among Us.exe")]
public sealed class UpdaterPlugin : BasePlugin
{
    public const string Id = "liiwind.toumira.updater";

    internal static ManualLogSource Logger { get; private set; } = null!;

    public override void Load()
    {
        Logger = Log;
        Updater.Start();
        new Harmony(Id).PatchAll();
    }
}
