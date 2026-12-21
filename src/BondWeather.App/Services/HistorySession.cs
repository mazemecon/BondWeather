using System.ComponentModel;
using BondWeather.Core;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>Shared official index history for the history and drawdown pages.</summary>
public sealed class HistorySession : INotifyPropertyChanged
{
    private readonly ChinaBondClient _client;
    private readonly CacheService _cache;
    private readonly AppSettings _settings;
    private readonly Dictionary<string, IndexSeries> _series = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyDictionary<BondGroup, IReadOnlyList<CurveWeatherDay>>> _monthlyWeather = new();
    private IReadOnlyList<GovernmentYieldPoint> _tenYearYields = [];
    private string? _tenYearYieldError;
    private bool _isBusy;
    private string? _error;
    private string _selectedBenchmarkId;

    public HistorySession(ChinaBondClient client, CacheService cache, AppSettings settings)
    {
        _client = client;
        _cache = cache;
        _settings = settings;
        _selectedBenchmarkId = Benchmarks.Get(settings.SelectedBenchmarkId).Id;
        foreach (var benchmark in Benchmarks.All)
        {
            var cached = _cache.LoadHistory(benchmark.Id);
            if (cached is not null)
                _series[benchmark.Id] = cached with { Notice = "当前展示本地缓存，正在获取最新指数。" };
        }
        var cachedYields = _cache.LoadTenYearYields();
        if (cachedYields is { Count: > 0 }) _tenYearYields = cachedYields;
    }

    public bool IsBusy => _isBusy;
    public string? Error => _error;
    public IReadOnlyList<BenchmarkInfo> Catalog => Benchmarks.All;
    public IReadOnlyList<GovernmentYieldPoint> TenYearYields => _tenYearYields;
    public string? TenYearYieldError => _tenYearYieldError;

    public string SelectedBenchmarkId
    {
        get => _selectedBenchmarkId;
        set
        {
            var id = Benchmarks.Get(value).Id;
            if (_selectedBenchmarkId == id) return;
            _selectedBenchmarkId = id;
            _settings.SelectedBenchmarkId = id;
            _settings.Save();
            if (System.Windows.Application.Current is App app)
                app.TraceQa("QA benchmark selection -> " + id);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedBenchmarkId)));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public IndexSeries? CurrentSeries =>
        _series.TryGetValue(_selectedBenchmarkId, out var series) ? series : null;

    public IndexSeries? GetSeries(string benchmarkId) =>
        _series.TryGetValue(Benchmarks.Get(benchmarkId).Id, out var series) ? series : null;

    /// <summary>Curve-derived weather for a calendar month (through the latest data date).</summary>
    public async Task<IReadOnlyDictionary<BondGroup, IReadOnlyList<CurveWeatherDay>>> GetMonthlyWeatherAsync(
        int year, int month, DateTime latestDate, CancellationToken ct = default)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var end = monthEnd < latestDate.Date ? monthEnd : latestDate.Date;
        if (end < monthStart) return new Dictionary<BondGroup, IReadOnlyList<CurveWeatherDay>>();
        var key = $"{year:D4}-{month:D2}-{end:yyyyMMdd}";
        if (_monthlyWeather.TryGetValue(key, out var cached)) return cached;
        var loaded = await _client.GetCurveWeatherRangeAsync(monthStart, end, ct);
        _monthlyWeather[key] = loaded;
        return loaded;
    }

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    public Task RefreshAllAsync() => RefreshCoreAsync(includeTenYearYield: true);

    /// <summary>
    /// Refresh only the three official wealth indices (used by the 60-second
    /// auto-refresh loop; the 10-year yield curve is refreshed on full refreshes).
    /// </summary>
    public Task RefreshIndicesAsync() => RefreshCoreAsync(includeTenYearYield: false);

    private async Task RefreshCoreAsync(bool includeTenYearYield)
    {
        if (_isBusy) return;
        _isBusy = true;
        _error = null;
        RaiseState();
        var failures = 0;
        var tasks = Benchmarks.All.Select(async benchmark =>
        {
            try
            {
                var fresh = await _client.GetHistoryAsync(benchmark);
                _series[benchmark.Id] = fresh;
                _cache.SaveHistory(fresh);
            }
            catch
            {
                Interlocked.Increment(ref failures);
                if (_series.TryGetValue(benchmark.Id, out var old))
                    _series[benchmark.Id] = old with { IsFromCache = true };
            }
        });
        await Task.WhenAll(includeTenYearYield ? tasks.Append(RefreshTenYearYieldAsync()) : tasks);

        if (failures > 0)
        {
            _error = _series.Count > 0
                ? $"有 {failures} 个指数未更新成功，已保留最近一次可用数据。"
                : "官方指数数据暂时不可用，请检查网络后重试。";
        }
        _isBusy = false;
        RaiseState();
    }

    private async Task RefreshTenYearYieldAsync()
    {
        try
        {
            var points = await _client.GetTenYearTreasuryYieldAsync(new DateTime(2006, 3, 1), BeijingClock.Now.Date);
            if (points.Count > 0)
            {
                _tenYearYields = points;
                _tenYearYieldError = null;
                _cache.SaveTenYearYields(points);
            }
            else if (_tenYearYields.Count == 0)
            {
                _tenYearYieldError = "十年期国债收益率暂无数据。";
            }
        }
        catch
        {
            _tenYearYieldError = _tenYearYields.Count > 0
                ? "十年期国债收益率更新失败，当前展示本地缓存。"
                : "十年期国债收益率暂时不可用。";
        }
    }

    private void RaiseState()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
