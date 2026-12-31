using System.Text.Json;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Ogre;
using Meitou.Modding;

namespace LookExport;

/// <summary>
/// The game data as a session reads it: the install's core files and mods, each enabled code mod's data phase (docs/modding.md "Data phase") run
/// in load order, so records a code mod makes (Chocolate Robotics Expansion's armour) exist.
/// </summary>
sealed class GameLoad
{
    /// <summary>
    /// The install.
    /// </summary>
    public required GameInstall Install { get; init; }

    /// <summary>
    /// The merged records.
    /// </summary>
    public required GameDatabase Data { get; init; }

    /// <summary>
    /// Finds the game's files (meshes, textures) through the mods loaded.
    /// </summary>
    public required AssetLocator Assets { get; init; }

    /// <summary>
    /// The .mod names loaded, without the extension, in order.
    /// </summary>
    public required IReadOnlyList<string> Mods { get; init; }

    /// <summary>
    /// Loads the install at <paramref name="kenshi"/> (null: KENSHI_PATH, meitou.local.json or Steam's) with <paramref name="mods"/> (null: its
    /// mods.cfg).
    /// </summary>
    public static GameLoad Open(string? kenshi, IReadOnlyList<string>? mods)
    {
        var install = (kenshi is null ? GameInstall.Locate() : GameInstall.Open(kenshi))
            ?? throw new InvalidOperationException("no Kenshi install found: pass --kenshi or set KENSHI_PATH");
        if (mods is not null) UseMods(install, mods);

        var order = LoadOrder.FromInstall(install);
        GameResources.UseLoadOrder(install, order);
        var data = GameDatabase.Load(order, RunDataPhases(install));
        return new GameLoad
        {
            Install = install,
            Data = data,
            Assets = new AssetLocator(install),
            Mods = [.. order.Entries.Where(e => !LoadOrder.BaseFiles.Contains(e.Name)).Select(e => Path.GetFileNameWithoutExtension(e.Name))],
        };
    }

    /// <summary>
    /// Makes the session's mods.cfg a temporary one naming <paramref name="mods"/> (folder names or code mod ids) in order.
    /// </summary>
    static void UseMods(GameInstall install, IReadOnlyList<string> mods)
    {
        var onDisk = ModList.Discover(install);
        var names = mods.Select(m => ModName(onDisk, m)).ToList();
        string cfg = Path.Combine(Path.GetTempPath(), $"look-export-{Environment.ProcessId}-mods.cfg");
        ModList.WriteModsCfg(cfg, names);
        ModList.UseModsCfg(cfg);
    }

    /// <summary>
    /// The mod's name (its .mod file's) for <paramref name="nameOrId"/>: a mod's own name, else the code mod whose meitou.json id it is.
    /// </summary>
    static string ModName(List<ModInfo> onDisk, string nameOrId)
    {
        if (onDisk.FirstOrDefault(m => string.Equals(m.Name, nameOrId, StringComparison.OrdinalIgnoreCase)) is { } named) return named.Name;
        if (onDisk.FirstOrDefault(m => m.HasCode && CodeId(m) is { } id && string.Equals(id, nameOrId, StringComparison.OrdinalIgnoreCase)) is { } coded)
            return coded.Name;

        throw new InvalidOperationException($"no mod '{nameOrId}' in the mods folders (a folder name or a code mod's id)");
    }

    /// <summary>
    /// The id in a code mod's meitou.json; null when it has none or the file doesn't read.
    /// </summary>
    static string? CodeId(ModInfo mod)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(mod.Folder, ModList.CodeManifestFile)));
            return doc.RootElement.TryGetProperty("id", out var id) ? id.GetString() : null;
        }
        catch (Exception e) when (e is IOException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The data phase: the enabled code mods' code loaded and each one declaring a data phase edits the merged records, in load order. The host
    /// asks each mod's entry type, so every enabled one is named.
    /// </summary>
    static Action<GameDatabase> RunDataPhases(GameInstall install) => data =>
    {
        var (enabled, disabled) = ModHost.CodeMods(install, includeServerOnly: false);
        if (enabled.Count == 0) return;

        Console.Error.WriteLine($"data phase: loading the code of {enabled.Count} code mod(s)");
        var host = ModHost.Prepare(enabled, disabled);
        host.EditData(data, enabled.Select(m => m.Name).ToHashSet(StringComparer.Ordinal));
    };
}
