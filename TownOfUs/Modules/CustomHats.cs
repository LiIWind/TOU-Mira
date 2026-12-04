using System.Reflection;
using BepInEx;

namespace TownOfUs.Modules;

/// <summary>
/// Hats that ship inside the mod. They are written to the folder of Corsac Cosmetics, which reads it only after every
/// plugin has loaded, so they show up on the first start.
/// </summary>
public static class CustomHats
{
    private const string Prefix = ".Resources.CustomHats.";

    public static void Install()
    {
        try
        {
            var folder = Path.Combine(Paths.GameRootPath, "CorsacCosmetics", "Hats");
            var assembly = Assembly.GetExecutingAssembly();
            foreach (var name in assembly.GetManifestResourceNames())
            {
                var index = name.IndexOf(Prefix, StringComparison.Ordinal);
                if (index < 0)
                {
                    continue;
                }

                using var stream = assembly.GetManifestResourceStream(name)!;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);
                var bytes = memory.ToArray();

                var path = Path.Combine(folder, name[(index + Prefix.Length)..]);
                if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                {
                    continue;
                }

                Directory.CreateDirectory(folder);
                File.WriteAllBytes(path, bytes);
            }
        }
        catch (Exception e)
        {
            Error($"Could not install the hats: {e.Message}");
        }
    }
}
