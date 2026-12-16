using System.IO;
using System.Security;
using Microsoft.Win32;
using TowersOfBabble.Steam;

namespace TowersOfBabble.Desktop;

internal static class GameInstall
{
    public static string? FindUnitsFile() => SteamGameInstall.FindCatalog(SteamRoots(),
        Path.Combine("TowersOfBabble_Data", "StreamingAssets", "units.json"));

    private static IEnumerable<string> SteamRoots()
    {
        if (FindRegisteredSteamPath() is { } steamPath) yield return steamPath;
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (programFiles.Length > 0) yield return Path.Combine(programFiles, "Steam");
        foreach (DriveInfo drive in DriveInfo.GetDrives().Where(drive => drive.DriveType == DriveType.Fixed))
        {
            yield return Path.Combine(drive.RootDirectory.FullName, "SteamLibrary");
            yield return Path.Combine(drive.RootDirectory.FullName, "Steam");
        }
    }

    private static string? FindRegisteredSteamPath()
    {
        try
        {
            using RegistryKey? steam = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            return steam?.GetValue("SteamPath") as string;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }
}
