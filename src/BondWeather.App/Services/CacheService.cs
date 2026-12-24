using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

public sealed class CacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false,
    };

    public CacheService()
    {
        AppPaths.Ensure();
    }

    public MarketSnapshot? LoadMarketSnapshot()
    {
        var value = Load<MarketSnapshot>(Path.Combine(AppPaths.CacheDirectory, "market-latest.json"));
        return value is null ? null : value with { IsFromCache = true };
    }

    public void SaveMarketSnapshot(MarketSnapshot snapshot)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "market-latest.json"), snapshot);
    }

    public EstimateState? LoadEstimateState()
    {
        var value = Load<EstimateState>(Path.Combine(AppPaths.CacheDirectory, "estimate-state.json"));
        return value is null
            ? null
            : value with { Snapshot = value.Snapshot with { IsFromCache = true } };
    }

    public void SaveEstimateState(EstimateState state)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "estimate-state.json"), state);
    }

    public YieldCurveShiftSet? LoadYieldCurves()
    {
        return Load<YieldCurveShiftSet>(Path.Combine(AppPaths.CacheDirectory, "yield-curves.json"));
    }

    public void SaveYieldCurves(YieldCurveShiftSet curves)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "yield-curves.json"), curves);
    }

    public List<GovernmentYieldPoint>? LoadTenYearYields()
    {
        return Load<List<GovernmentYieldPoint>>(Path.Combine(AppPaths.CacheDirectory, "ten-year-yield.json"));
    }

    public void SaveTenYearYields(IReadOnlyList<GovernmentYieldPoint> points)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "ten-year-yield.json"), points);
    }

    public IndexSeries? LoadHistory(string benchmarkId)
    {
        var value = Load<IndexSeries>(Path.Combine(AppPaths.CacheDirectory, $"history-{benchmarkId}.json"));
        return value is null ? null : value with { IsFromCache = true };
    }

    public void SaveHistory(IndexSeries series)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, $"history-{series.BenchmarkId}.json"), series);
    }

    public ValuationInputs? LoadValuationInputs()
    {
        var value = Load<ValuationInputs>(Path.Combine(AppPaths.CacheDirectory, "valuation-inputs.json"));
        if (value is not null) value.IsFromCache = true;
        return value;
    }

    public void SaveValuationInputs(ValuationInputs inputs)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "valuation-inputs.json"), inputs);
    }

    public DividendIndexSeries? LoadGrowthSeries(string indexId)
    {
        var value = Load<DividendIndexSeries>(Path.Combine(AppPaths.CacheDirectory, $"growth-{indexId}.json"));
        return value is null ? null : value with { IsFromCache = true };
    }

    public void SaveGrowthSeries(DividendIndexSeries series)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, $"growth-{series.IndexId}.json"), series);
    }

    /// <summary>Daily closes of 中证红利 (000922) used by the growth model's 成长比值 indicator.</summary>
    public DividendIndexSeries? LoadGrowthBenchmarkSeries()
    {
        var value = Load<DividendIndexSeries>(Path.Combine(AppPaths.CacheDirectory, "growth-benchmark-000922.json"));
        return value is null ? null : value with { IsFromCache = true };
    }

    public void SaveGrowthBenchmarkSeries(DividendIndexSeries series)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "growth-benchmark-000922.json"), series);
    }

    public DividendValuationCache? LoadGrowthValuations()
    {
        var value = Load<DividendValuationCache>(Path.Combine(AppPaths.CacheDirectory, "growth-valuations.json"));
        if (value is null) return null;
        return new DividendValuationCache
        {
            FetchedAt = value.FetchedAt,
            Items = value.Items.Select(x => x with { IsFromCache = true }).ToList(),
        };
    }

    public void SaveGrowthValuations(DividendValuationCache cache)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "growth-valuations.json"), cache);
    }

    public DividendIndexSeries? LoadDividendSeries(string indexId)
    {
        var value = Load<DividendIndexSeries>(Path.Combine(AppPaths.CacheDirectory, $"dividend-{indexId}.json"));
        return value is null ? null : value with { IsFromCache = true };
    }

    public void SaveDividendSeries(DividendIndexSeries series)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, $"dividend-{series.IndexId}.json"), series);
    }

    public DividendValuationCache? LoadDividendValuations()
    {
        var value = Load<DividendValuationCache>(Path.Combine(AppPaths.CacheDirectory, "dividend-valuations.json"));
        if (value is null) return null;
        return new DividendValuationCache
        {
            FetchedAt = value.FetchedAt,
            Items = value.Items.Select(x => x with { IsFromCache = true }).ToList(),
        };
    }

    public void SaveDividendValuations(DividendValuationCache cache)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "dividend-valuations.json"), cache);
    }

    public GoldInputs? LoadGoldInputs()
    {
        var value = Load<GoldInputs>(Path.Combine(AppPaths.CacheDirectory, "gold-inputs.json"));
        if (value is not null) value.IsFromCache = true;
        return value;
    }

    public void SaveGoldInputs(GoldInputs inputs)
    {
        Save(Path.Combine(AppPaths.CacheDirectory, "gold-inputs.json"), inputs);
    }

    private static T? Load<T>(string path) where T : class
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void Save<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(value, JsonOptions));
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A cache write failure must not break the live view.
        }
    }
}
