using System.Text.RegularExpressions;

namespace TowersOfBabble.Steam;

public static partial class SteamGameInstall
{
    // The Steam metadata is shared. Desktop hosts supply their Steam roots and
    // the catalog's path relative to the installed game's directory.
    public static string? FindCatalog(IEnumerable<string> steamRoots, string relativeCatalogPath)
    {
        var libraries = new HashSet<string>(
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (string root in steamRoots)
        {
            if (!Path.IsPathFullyQualified(root)) continue;
            libraries.Add(root);
            string? configuration = ReadIfAvailable(Path.Combine(root, "steamapps", "libraryfolders.vdf"));
            if (configuration is null) continue;
            foreach (Match match in PathEntry().Matches(configuration))
            {
                string path = match.Groups[1].Value.Replace(@"\\", @"\");
                if (Path.IsPathFullyQualified(path)) libraries.Add(path);
            }
        }

        foreach (string library in libraries)
        {
            string steamApps = Path.Combine(library, "steamapps");
            string install = "Towers of Babble";
            string? manifest = ReadIfAvailable(Path.Combine(steamApps, "appmanifest_4984400.acf"));
            if (manifest is not null && InstallEntry().Match(manifest) is { Success: true } entry)
            {
                string name = entry.Groups[1].Value;
                if (name.IndexOfAny(['/', '\\', ':']) < 0 && name is not ("." or "..")) install = name;
            }
            string path = Path.Combine(steamApps, "common", install, relativeCatalogPath);
            if (File.Exists(path) && File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "blacklist.txt")))
                return path;
        }
        return null;
    }

    private static string? ReadIfAvailable(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return null; }
    }

    [GeneratedRegex("""(?m)^\s*"path"\s+"([^"]+)"(?=\s|$)""")]
    private static partial Regex PathEntry();

    [GeneratedRegex("""(?m)^\s*"installdir"\s+"([^"]+)"(?=\s|$)""")]
    private static partial Regex InstallEntry();
}
