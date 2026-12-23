using System.Collections;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.PluginLoading;
using MiraAPI.Roles;
using Reactor.Utilities;
using UnityEngine;

namespace TownOfUs.Patches.Options;

// Keep MiraAPI's packet handling, notifications and lobby refresh. Only change how it
// writes the resulting configuration when several clients share the same directory.
[HarmonyPatch]
internal static class ConfigSyncPatch
{
    private static readonly HashSet<ConfigFile> Pending = [];

    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(ModdedOptionsManager), "HandleSyncOptions");
        yield return AccessTools.Method(typeof(CustomRoleManager), "HandleSyncRoleOptions");
    }

    [HarmonyPrefix]
    private static void Prefix(out Dictionary<ConfigFile, bool> __state)
    {
        __state = new();
        foreach (var id in IL2CPPChainloader.Instance.Plugins.Keys)
        {
            if (MiraPluginManager.GetPluginByGuid(id)?.PluginConfig is { } config)
                __state.TryAdd(config, config.SaveOnConfigSet);
        }
    }

    // Both handlers disable automatic saving for every plugin before processing a packet.
    // Even an exception in a single option must not leave the other plugins disabled.
    [HarmonyFinalizer]
    private static void Finalizer(Dictionary<ConfigFile, bool>? __state)
    {
        if (__state == null) return;
        foreach (var (config, previous) in __state)
            config.SaveOnConfigSet = previous;
    }

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
        instructions.MethodReplacer(AccessTools.Method(typeof(ConfigFile), nameof(ConfigFile.Save)),
            AccessTools.Method(typeof(ConfigSyncPatch), nameof(Save)));

    internal static void Save(ConfigFile config)
    {
        if (Pending.Contains(config) || TrySave(config)) return;
        Pending.Add(config);
        Coroutines.Start(Retry(config));
    }

    // BepInEx opens a single-writer stream. Retry sharing/lock violations on the main
    // thread, coalescing any further packets into the same, up-to-date ConfigFile.
    private static bool TrySave(ConfigFile config)
    {
        try
        {
            config.Save();
        }
        catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33)
        {
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error($"Could not save {config.ConfigFilePath}: {ex.Message}");
        }
        return true;
    }

    private static IEnumerator Retry(ConfigFile config)
    {
        try
        {
            for (var i = 0; i < 6; ++i)
            {
                yield return new WaitForSecondsRealtime(0.05f * (1 << i));
                if (TrySave(config)) yield break;
            }
            Error($"Could not save {config.ConfigFilePath}: file still in use.");
        }
        finally
        {
            Pending.Remove(config);
        }
    }
}
