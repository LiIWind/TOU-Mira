using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using BepInEx;

namespace TouMiraUpdater;

internal sealed record ModFile(string Name, string Url, string? Sha256);

internal sealed record ModRelease(string Tag, string Title, DateTime Published, Dictionary<string, ModFile> Files);

/// <summary>
/// Reads the releases on GitHub and swaps the DLLs of the mod. A loaded DLL cannot be overwritten, but it can be renamed,
/// so the new files are used after a restart.
/// </summary>
internal static class Updater
{
    public const string Repo = "LiIWind/TOU-Mira";
    public const string ModDll = "TownOfUsMira.dll";

    // AleLuduMod (MIT, townofus-pl/AleLuduMod) lets more than 15 players fit in meetings, vitals and the Shapeshifter menu.
    private static readonly string[] Dlls =
        [ModDll, "MiraAPI.dll", "AchievementsAPI.dll", "TouMiraUpdater.dll", "AleLuduMod.dll"];

    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "TouMiraUpdater" } },
        Timeout = TimeSpan.FromMinutes(5),
    };

    /// <summary>Gets the releases with the mod, the newest first.</summary>
    public static Task<List<ModRelease>>? Releases { get; private set; }

    /// <summary>Gets the release installed in this session. It is used after a restart.</summary>
    public static string? PendingTag { get; private set; }

    public static Task? Install { get; private set; }

    // Hashes of the DLLs on disk at startup, by file name (missing files are left out).
    private static readonly Dictionary<string, string> InstalledHashes = new(StringComparer.OrdinalIgnoreCase);

    public static void Start()
    {
        CleanUp();
        foreach (var dll in Dlls)
        {
            try
            {
                var path = LocalPath(dll);
                if (File.Exists(path))
                {
                    InstalledHashes[dll] = Hash(File.ReadAllBytes(path));
                }
            }
            catch (Exception e)
            {
                UpdaterPlugin.Logger.LogWarning($"Could not read {dll}: {e.Message}");
            }
        }

        Releases = Task.Run(GetReleases);
    }

    /// <summary>
    /// A release counts as installed only when every one of its files is on disk as released, so a file added to the
    /// releases later (like AleLuduMod) shows up as an update.
    /// </summary>
    public static bool IsInstalled(ModRelease release)
    {
        if (PendingTag != null)
        {
            return release.Tag == PendingTag;
        }

        if (release.Files[ModDll].Sha256 == null)
        {
            return false;
        }

        foreach (var file in release.Files.Values)
        {
            if (!InstalledHashes.TryGetValue(file.Name, out var local))
            {
                return false;
            }

            if (file.Sha256 != null && !string.Equals(file.Sha256, local, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    public static void StartInstall(ModRelease release)
    {
        if (Install is { IsCompleted: false })
        {
            return;
        }

        Install = Task.Run(() => InstallAsync(release));
    }

    // Files of an earlier switch. They are not loaded any more.
    private static void CleanUp()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(Paths.PluginPath, "*.*", SearchOption.AllDirectories)
                         .Where(x => x.EndsWith(".old", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".new", StringComparison.OrdinalIgnoreCase))
                         .Where(x => Dlls.Any(dll => Path.GetFileName(x).StartsWith(dll, StringComparison.OrdinalIgnoreCase))))
            {
                File.Delete(file);
            }
        }
        catch (Exception e)
        {
            UpdaterPlugin.Logger.LogWarning($"Could not remove old files: {e.Message}");
        }
    }

    /// <summary>Where the DLL is now, or the plugin folder when it is missing.</summary>
    private static string LocalPath(string dll) =>
        Directory.EnumerateFiles(Paths.PluginPath, dll, SearchOption.AllDirectories).FirstOrDefault()
        ?? Path.Combine(Paths.PluginPath, dll);

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static async Task<List<ModRelease>> GetReleases()
    {
        var json = await Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases?per_page=100");
        using var document = JsonDocument.Parse(json);

        var result = new List<ModRelease>();
        foreach (var release in document.RootElement.EnumerateArray())
        {
            if (release.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True)
            {
                continue;
            }

            var files = new Dictionary<string, ModFile>(StringComparer.OrdinalIgnoreCase);
            foreach (var asset in release.GetProperty("assets").EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? string.Empty;
                if (!Dlls.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                var digest = asset.TryGetProperty("digest", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                var sha256 = digest != null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : null;
                files[name] = new ModFile(name, asset.GetProperty("browser_download_url").GetString()!, sha256);
            }

            if (!files.ContainsKey(ModDll))
            {
                continue;
            }

            var tag = release.GetProperty("tag_name").GetString()!;
            var title = release.TryGetProperty("name", out var nameValue) && nameValue.GetString() is { Length: > 0 } text ? text : tag;
            var published = release.TryGetProperty("published_at", out var date) && date.ValueKind == JsonValueKind.String
                ? DateTime.Parse(date.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal)
                : DateTime.MinValue;
            result.Add(new ModRelease(tag, title, published, files));
        }

        return result.OrderByDescending(x => x.Published).ToList();
    }

    private static async Task InstallAsync(ModRelease release)
    {
        // Everything is downloaded and checked first, so a failed download changes nothing.
        var staged = new List<(string Target, string Temp)>();
        try
        {
            foreach (var file in release.Files.Values)
            {
                var target = LocalPath(file.Name);
                if (file.Sha256 != null && File.Exists(target) && Hash(await File.ReadAllBytesAsync(target)) == file.Sha256)
                {
                    continue;
                }

                var bytes = await Http.GetByteArrayAsync(file.Url);
                if (file.Sha256 != null && Hash(bytes) != file.Sha256)
                {
                    throw new InvalidDataException($"{file.Name} pobrał się z błędem. Spróbuj jeszcze raz.");
                }

                var temp = target + ".new";
                await File.WriteAllBytesAsync(temp, bytes);
                staged.Add((target, temp));
            }
        }
        catch
        {
            foreach (var (_, temp) in staged)
            {
                File.Delete(temp);
            }

            throw;
        }

        foreach (var (target, temp) in staged)
        {
            if (File.Exists(target))
            {
                // Unique, because the file of an earlier switch in this session may still be loaded.
                File.Move(target, $"{target}.{DateTime.UtcNow.Ticks}.old");
            }

            File.Move(temp, target);
        }

        PendingTag = release.Tag;
        UpdaterPlugin.Logger.LogInfo($"Installed {release.Tag}, used after a restart.");
    }
}
