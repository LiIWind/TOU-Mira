using HarmonyLib;
using MiraAPI.Presets;

namespace TownOfUs.Patches.Options;

/// <summary>
/// MiraAPI loads a preset's options only into memory, not into the settings file, so after a restart the game came
/// back with the settings from before the preset. This writes them to the settings file as well.
/// </summary>
[HarmonyPatch(typeof(OptionPreset), nameof(OptionPreset.LoadPreset))]
public static class PresetLoadPatch
{
    public static void Postfix(OptionPreset __instance)
    {
        try
        {
            var config = __instance.PluginConfig;
            var saveOnSet = config.SaveOnConfigSet;
            config.SaveOnConfigSet = false;
            try
            {
                foreach (var option in __instance.Plugin.Options)
                {
                    if (!option.IncludeInPreset || option.ConfigDefinition is not { } definition ||
                        !config.ContainsKey(definition))
                    {
                        continue;
                    }

                    var value = option.GetType().GetProperty("Value")?.GetValue(option);
                    if (value != null)
                    {
                        config[definition].BoxedValue = value;
                    }
                }
            }
            finally
            {
                config.SaveOnConfigSet = saveOnSet;
            }
            ConfigSyncPatch.Save(config);
        }
        catch (Exception e)
        {
            Error($"Could not save the loaded preset {__instance.Name}: {e}");
        }
    }
}
