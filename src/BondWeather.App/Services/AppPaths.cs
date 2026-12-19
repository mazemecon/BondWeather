using System.IO;

namespace BondWeather.App.Services;

public static class AppPaths
{
    public static string Root =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BondWeather");

    public static string CacheDirectory => Path.Combine(Root, "cache");
    public static string SettingsFile => Path.Combine(Root, "settings.json");
    public static string ExtraMetadataFile => Path.Combine(CacheDirectory, "bond_meta_extra.json");

    public static void Ensure()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(CacheDirectory);
    }
}
