using System.Globalization;

namespace TouMiraUpdater;

/// <summary>
/// A pending marker covers the entire group of DLLs. Each replacement keeps its original next
/// to the target until all replacements have succeeded. Recovery can itself be interrupted.
/// </summary>
internal sealed class PluginFileUpdate : IDisposable
{
    private readonly string _root;
    private readonly string[] _dlls;
    private readonly FileStream _lock;
    private readonly string _id = DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);
    private readonly List<string> _targets = [];

    public PluginFileUpdate(string root, string[] dlls)
    {
        _root = root;
        _dlls = dlls;
        _lock = new FileStream(Path.Combine(root, ".lilwind-update.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
    }

    private string Marker(string id) => Path.Combine(_root, $".lilwind-{id}.pending");

    public async Task StageAsync(string target, byte[] bytes)
    {
        _targets.Add(target);
        await File.WriteAllBytesAsync($"{target}.{_id}.new", bytes);
    }

    public void Commit()
    {
        if (_targets.Count == 0)
        {
            return;
        }

        var marker = Marker(_id);
        File.Create(marker).Dispose();
        try
        {
            foreach (var target in _targets)
            {
                var stage = $"{target}.{_id}";
                if (File.Exists(target))
                {
                    File.Replace(stage + ".new", target, stage + ".old");
                }
                else
                {
                    File.Create(stage + ".added").Dispose();
                    File.Move(stage + ".new", target);
                }
            }

            File.Delete(marker);
        }
        catch
        {
            RollBack(_id, _targets);
            throw;
        }
    }

    private void RollBack(string id, IEnumerable<string> targets)
    {
        foreach (var target in targets.Reverse())
        {
            var stage = $"{target}.{id}";
            if (File.Exists(stage + ".old"))
            {
                File.Move(stage + ".old", target, true);
            }
            else if (File.Exists(stage + ".added") && !File.Exists(stage + ".new") && File.Exists(target))
            {
                File.Move(target, stage + ".new");
            }
        }

        File.Delete(Marker(id));

        // Recovery took its directory snapshot before rollback moved added DLLs back to .new.
        foreach (var target in targets)
        {
            TryDelete($"{target}.{id}.new");
        }
    }

    public void Recover()
    {
        // Only recognize our exact filenames. Never use a path supplied by a marker.
        var files = new List<(string Target, string Id, string Kind, string Path)>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.dll.*", SearchOption.AllDirectories))
        {
            var kind = Path.GetExtension(path);
            if (kind is not (".old" or ".new" or ".added"))
            {
                continue;
            }

            var stage = Path.ChangeExtension(path, null);
            var id = Path.GetExtension(stage).TrimStart('.');
            var target = Path.ChangeExtension(stage, null);
            if (long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _) &&
                _dlls.Contains(Path.GetFileName(target), StringComparer.OrdinalIgnoreCase))
            {
                files.Add((target, id, kind, path));
            }
        }

        foreach (var marker in Directory.EnumerateFiles(_root, ".lilwind-*.pending"))
        {
            var id = Path.GetFileNameWithoutExtension(marker)[".lilwind-".Length..];
            if (long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                RollBack(id, files.Where(x => x.Id == id).Select(x => x.Target).Distinct());
            }
        }

        // Older versions could stop between moving the original away and installing its replacement.
        foreach (var file in files.OrderByDescending(x => long.Parse(x.Id, CultureInfo.InvariantCulture)))
        {
            if (file.Kind == ".old" && File.Exists(file.Path) && !File.Exists(file.Target))
            {
                File.Move(file.Path, file.Target);
                continue;
            }

            TryDelete(file.Path);
        }
    }

    private static void TryDelete(string path)
    {
        // The game can keep a previously loaded DLL locked until it exits.
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning($"Cleanup deferred for {path}: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (!File.Exists(Marker(_id)))
        {
            foreach (var target in _targets)
            {
                TryDelete($"{target}.{_id}.new");
                TryDelete($"{target}.{_id}.added");
            }
        }

        _lock.Dispose();
    }
}
