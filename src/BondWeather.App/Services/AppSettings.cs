using System.IO;
using System.Text.Json;

namespace BondWeather.App.Services;

public sealed class AppSettings
{
    public double DrawdownThresholdPct { get; set; } = 3.0;
    public string SelectedBenchmarkId { get; set; } = "new_composite";
    /// <summary>User-defined cold threshold (0-100°) of the 债市温度计; below it the arc/curve is blue.</summary>
    public double BondThermometerColdThreshold { get; set; } = 40;
    /// <summary>User-defined cold threshold (0-100°) of the 红利温度计; below it the arc/curve is blue.</summary>
    public double DividendThermometerColdThreshold { get; set; } = 40;
    /// <summary>User-defined cold threshold (0-100°) of the 金价温度计; below it the gauge/curve is blue.</summary>
    public double GoldThermometerColdThreshold { get; set; } = 40;
    /// <summary>User-defined cold threshold (0-100°) of the 成长温度计; below it the gauge/curve is blue.</summary>
    public double GrowthThermometerColdThreshold { get; set; } = 40;

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(AppPaths.SettingsFile)) return new AppSettings();
            var json = File.ReadAllText(AppPaths.SettingsFile);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return loaded ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            AppPaths.Ensure();
            var temp = AppPaths.SettingsFile + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, AppPaths.SettingsFile, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Settings persistence is best-effort.
        }
    }
}
