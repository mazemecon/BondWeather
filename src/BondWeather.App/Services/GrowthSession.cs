using System.Collections.Concurrent;
using System.ComponentModel;
using BondWeather.Core;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>
/// Loads and caches the daily close series, the intraday real-time quotes, the
/// minute series and the valuation inputs behind the 成长 page. The growth section
/// mirrors the 红利 page: CSI-published indices (中证A500, 科创50) come from the
/// official CSI index-perf endpoint, 创业板指 (sz399006) comes from Tencent's public
/// kline endpoint, 恒生互联网 (HKHSIII) daily history comes from Xueqiu's public kline
/// endpoint, intraday quotes come from Xueqiu (all four indices) and valuation inputs
/// are the 易方达指数直通车 CDN series (PE / PB / dividend yield, all four codes
/// covered). Each index is cached independently so a single failing source never
/// blanks the rest, and growth caches are stored under growth-*.json so the 红利
/// page's caches stay untouched.
/// </summary>
public sealed class GrowthSession : INotifyPropertyChanged
{
    // CSI index-perf returns the full daily history back to 2012 in a single
    // request; Tencent history is fetched in 7-year chunks back to the same start.
    private static readonly DateTime HistoryStart = new(2012, 1, 1);

    // Once a full history is loaded, a refresh only asks for a short recent window
    // and merges it into the stored series. This keeps each poll small enough for
    // the rate-limited CSI endpoint and Tencent's kline endpoint.
    private const int IncrementalLookbackDays = 21;

    private readonly DividendIndexClient _client;
    private readonly DividendQuoteClient _quoteClient;
    private readonly EfIndexValuationClient _efValuationClient;
    private readonly CacheService _cache;
    private readonly Dictionary<string, DividendIndexSeries> _series = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DividendQuote> _quotes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DividendIntradaySeries> _intraday = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DividendValuationRaw> _valuations = new(StringComparer.Ordinal);
    private DividendIndexSeries? _benchmarkSeries;
    private bool _isBusy;
    private bool _historyBusy;
    private bool _quoteBusy;
    private bool _intradayBusy;
    private string? _error;
    private string? _historyNotice;
    private string? _quoteNotice;
    private string? _valuationNotice;
    private bool _hasLoadedOnce;
    private DateTime _quotesFetchedAt;
    private DateTime _intradayFetchedAt;
    private DateTime _intradayFetchedUtc = DateTime.MinValue;
    private DateTime _valuationFetchedAt;

    public GrowthSession(
        DividendIndexClient client,
        DividendQuoteClient quoteClient,
        EfIndexValuationClient efValuationClient,
        CacheService cache)
    {
        _client = client;
        _quoteClient = quoteClient;
        _efValuationClient = efValuationClient;
        _cache = cache;
        foreach (var info in GrowthIndexCatalog.All)
        {
            var cached = _cache.LoadGrowthSeries(info.Id);
            if (cached is { Points.Count: > 1 }) _series[info.Id] = cached;
        }
        _benchmarkSeries = _cache.LoadGrowthBenchmarkSeries();
        var cachedValuations = _cache.LoadGrowthValuations();
        if (cachedValuations is not null)
        {
            // Keep only the indices in the current catalog so stale entries from a
            // previous index lineup are ignored (and dropped on the next save).
            foreach (var item in cachedValuations.Items)
                if (GrowthIndexCatalog.All.Any(x => x.Id == item.IndexId))
                    _valuations[item.IndexId] = item;
            _valuationFetchedAt = cachedValuations.FetchedAt;
        }
    }

    public bool IsBusy => _isBusy || _historyBusy || _quoteBusy || _intradayBusy;
    public string? Error => _error;
    public string? Notice => _historyNotice ?? _quoteNotice ?? _valuationNotice;
    public bool HasLoadedOnce => _hasLoadedOnce;
    public DateTime QuotesFetchedAt => _quotesFetchedAt;
    public DateTime IntradayFetchedAt => _intradayFetchedAt;
    public DateTime ValuationFetchedAt => _valuationFetchedAt;

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    public DividendIndexSeries? GetSeries(string indexId) =>
        _series.TryGetValue(indexId, out var series) ? series : null;

    public DividendQuote? GetQuote(string indexId) =>
        _quotes.TryGetValue(indexId, out var quote) ? quote : null;

    public DividendIntradaySeries? GetIntraday(string indexId) =>
        _intraday.TryGetValue(indexId, out var series) ? series : null;

    public DividendValuationRaw? GetValuation(string indexId) =>
        _valuations.TryGetValue(indexId, out var valuation) ? valuation : null;

    /// <summary>Daily closes of 中证红利 (000922), the benchmark of the 成长比值 indicator.</summary>
    public DividendIndexSeries? GetBenchmarkSeries() => _benchmarkSeries;

    /// <summary>Latest 10-year government yield from the local cache (empty when unavailable).</summary>
    public IReadOnlyList<GovernmentYieldPoint> GetTenYearYields() => _cache.LoadTenYearYields() ?? [];

    /// <summary>
    /// Full refresh: daily histories (from cache-backed official sources), real-time
    /// quotes and valuation inputs. Used when the page is opened and when the user
    /// presses “刷新行情”.
    /// </summary>
    public async Task RefreshAllAsync(bool includeIntraday = true)
    {
        if (_isBusy) return;
        _isBusy = true;
        _error = null;
        _historyNotice = null;
        _quoteNotice = null;
        _valuationNotice = null;
        RaiseState();
        try
        {
            var historyTask = RefreshHistoriesCoreAsync();
            var quoteTask = RefreshQuotesCoreAsync(includeIntraday);
            var valuationTask = RefreshValuationsCoreAsync();
            await Task.WhenAll(historyTask, quoteTask, valuationTask);
            _hasLoadedOnce = true;
            ApplyHistoryNotice(historyTask.Result);
            ApplyQuoteNotice(quoteTask.Result);
            ApplyValuationNotice(valuationTask.Result);
        }
        finally
        {
            _isBusy = false;
            RaiseState();
        }
    }

    /// <summary>
    /// Refresh the daily histories and valuation inputs (used by the 3-hour
    /// background refresh). Valuation data is published daily like the closes.
    /// </summary>
    public async Task RefreshHistoryAsync()
    {
        if (_isBusy || _historyBusy) return;
        _historyBusy = true;
        RaiseState();
        try
        {
            var historyTask = RefreshHistoriesCoreAsync();
            var valuationTask = RefreshValuationsCoreAsync();
            await Task.WhenAll(historyTask, valuationTask);
            ApplyHistoryNotice(historyTask.Result);
            ApplyValuationNotice(valuationTask.Result);
            _hasLoadedOnce = true;
        }
        finally
        {
            _historyBusy = false;
            RaiseState();
        }
    }

    /// <summary>
    /// Light refresh for the 60-second loop: only the four real-time quotes plus,
    /// when the 分时 range is on screen, the minute series. Never touches the
    /// rate-limited daily history endpoints.
    /// </summary>
    public async Task RefreshRealtimeAsync(bool includeIntraday = false)
    {
        if (_isBusy || _quoteBusy) return;
        _quoteBusy = true;
        RaiseState();
        try
        {
            var failures = await RefreshQuotesCoreAsync(includeIntraday);
            ApplyQuoteNotice(failures);
            _hasLoadedOnce = true;
        }
        finally
        {
            _quoteBusy = false;
            RaiseState();
        }
    }

    /// <summary>Fetch the intraday minute series for the four Xueqiu-covered indices.</summary>
    public async Task RefreshIntradayAsync()
    {
        if (_isBusy || _quoteBusy || _intradayBusy) return;
        _intradayBusy = true;
        RaiseState();
        try
        {
            await RefreshIntradayCoreAsync();
        }
        finally
        {
            _intradayBusy = false;
            RaiseState();
        }
    }

    /// <summary>Load minute data if it is missing or older than one minute.</summary>
    public Task EnsureIntradayFreshAsync()
    {
        if (_isBusy || _quoteBusy || _intradayBusy) return Task.CompletedTask;
        if (_intraday.Count > 0 && (DateTime.UtcNow - _intradayFetchedUtc).TotalSeconds < 55)
            return Task.CompletedTask;
        return RefreshIntradayAsync();
    }

    private async Task<int> RefreshHistoriesCoreAsync()
    {
        var today = BeijingClock.Now.Date;
        var start = HistoryStart;
        var failures = 0;

        var benchmarkTask = RefreshBenchmarkCoreAsync(today);
        var tasks = GrowthIndexCatalog.All.Select(async info =>
        {
            try
            {
                var existing = GetSeries(info.Id);
                var hasHistory = existing is { Points.Count: > 1 };
                var requestStart = start;
                var incremental = false;
                if (hasHistory)
                {
                    var cachedIsFull = existing!.FirstDate.Date <= HistoryStart.AddDays(60);
                    var lookbackStart = existing.LastDate.Date.AddDays(-IncrementalLookbackDays);
                    if (cachedIsFull && lookbackStart > start)
                    {
                        requestStart = lookbackStart;
                        incremental = true;
                    }
                }

                var fetched = await FetchHistoryAsync(info, requestStart, today);
                if (incremental && fetched.Count == 0)
                    throw new InvalidOperationException("增量刷新未返回数据。");
                var points = incremental
                    ? MergeIncremental(existing!.Points, fetched, requestStart)
                    : fetched;
                if (points.Count < 2)
                {
                    Interlocked.Increment(ref failures);
                    MarkCached(info.Id);
                    return;
                }
                var series = new DividendIndexSeries
                {
                    IndexId = info.Id,
                    DisplayName = info.Name,
                    Code = info.Code,
                    Source = info.Source,
                    Points = points,
                    FetchedAt = BeijingClock.Now,
                    IsFromCache = false,
                };
                _series[info.Id] = series;
                _cache.SaveGrowthSeries(series);
            }
            catch
            {
                Interlocked.Increment(ref failures);
                MarkCached(info.Id);
            }
        });
        await Task.WhenAll(tasks.Append(benchmarkTask));
        return failures;
    }

    /// <summary>
    /// Refresh 中证红利 (000922) daily closes used by the 成长比值 indicator. Failures
    /// are swallowed (the cached series, when present, stays in use and the indicator
    /// simply drops out if no history is available).
    /// </summary>
    private async Task RefreshBenchmarkCoreAsync(DateTime today)
    {
        try
        {
            var existing = _benchmarkSeries;
            var hasHistory = existing is { Points.Count: > 1 };
            var requestStart = HistoryStart;
            var incremental = false;
            if (hasHistory)
            {
                var cachedIsFull = existing!.FirstDate.Date <= HistoryStart.AddDays(60);
                var lookbackStart = existing.LastDate.Date.AddDays(-IncrementalLookbackDays);
                if (cachedIsFull && lookbackStart > HistoryStart)
                {
                    requestStart = lookbackStart;
                    incremental = true;
                }
            }
            var info = GrowthIndexCatalog.DividendBenchmark;
            var fetched = await _client.GetHistoryAsync(info, requestStart, today);
            if (incremental && fetched.Count == 0)
                throw new InvalidOperationException("增量刷新未返回数据。");
            var points = incremental
                ? MergeIncremental(existing!.Points, fetched, requestStart)
                : fetched;
            if (points.Count < 2) return;
            var series = new DividendIndexSeries
            {
                IndexId = info.Id,
                DisplayName = info.Name,
                Code = info.Code,
                Source = info.Source,
                Points = points,
                FetchedAt = BeijingClock.Now,
                IsFromCache = false,
            };
            _benchmarkSeries = series;
            _cache.SaveGrowthBenchmarkSeries(series);
        }
        catch
        {
            // The benchmark is optional: missing series simply removes 成长比值 from the score.
        }
    }

    /// <summary>
    /// Route one index's daily history to its provider: CSI / Tencent through
    /// <see cref="DividendIndexClient"/>, Hang Seng indices (恒生互联网 HKHSIII)
    /// through Xueqiu's kline endpoint on <see cref="DividendQuoteClient"/>.
    /// </summary>
    private Task<IReadOnlyList<DividendIndexPoint>> FetchHistoryAsync(
        DividendIndexInfo info, DateTime start, DateTime end) =>
        info.Provider == DividendIndexProvider.Xueqiu
            ? _quoteClient.GetDailyHistoryAsync(info, start, end)
            : _client.GetHistoryAsync(info, start, end);

    /// <summary>
    /// Refresh the valuation inputs for all four growth indices from 易方达指数直通车:
    /// PE / PB / PS / dividend yield / P/CF from the daily valuation files, and ROE /
    /// net-profit YoY growth from the quarterly financial-indicator file (published for
    /// the three A-share indices; 恒生互联网 has no file). When the source fails, the
    /// previously cached series are kept; a series that the fresh bundle lacks also
    /// keeps its cache.
    /// </summary>
    private async Task<int> RefreshValuationsCoreAsync()
    {
        var failures = 0;
        var updated = 0;
        var tasks = GrowthIndexCatalog.All.Select(async info =>
        {
            if (string.IsNullOrWhiteSpace(info.EfIndexCode)) return;

            var existing = GetValuation(info.Id);
            DividendSeriesBundle? bundle;
            try
            {
                bundle = await _efValuationClient.GetSeriesAsync(info.EfIndexCode);
            }
            catch
            {
                bundle = null;
            }

            if (bundle is null || !bundle.HasAny)
            {
                Interlocked.Increment(ref failures);
                MarkValuationCached(info.Id);
                return;
            }

            // Financial indicators (ROE / net-profit growth) are optional per index:
            // 恒生互联网 has no published file (404 -> empty), and a transient failure
            // keeps the cached series.
            GrowthFinancialSeries? financial;
            try
            {
                financial = await _efValuationClient.GetFinancialSeriesAsync(info.EfIndexCode);
            }
            catch
            {
                financial = null;
            }

            var pe = Include(bundle.PeSeries, existing?.PeSeries);
            var pb = Include(bundle.PbSeries, existing?.PbSeries);
            var ps = Include(bundle.PsSeries, existing?.PsSeries);
            var dy = Include(bundle.DividendYieldSeries, existing?.DividendYieldSeries);
            var cf = Include(bundle.CashFlowSeries, existing?.CashFlowSeries);
            var roe = Include(financial?.RoeSeries, existing?.RoeSeries);
            var growth = Include(financial?.NetProfitGrowthSeries, existing?.NetProfitGrowthSeries);
            var raw = new DividendValuationRaw
            {
                IndexId = info.Id,
                PeSeries = pe,
                PbSeries = pb,
                PsSeries = ps,
                DividendYieldSeries = dy,
                CashFlowSeries = cf,
                RoeSeries = roe,
                NetProfitGrowthSeries = growth,
                ValuationDate = MaxDate(LastDate(pe), LastDate(pb), LastDate(ps), LastDate(dy), LastDate(cf)),
                Source = "易方达指数直通车（PE / PB / PS / 股息率 / 市现率 / ROE / 净利润增速）",
                FetchedAt = BeijingClock.Now,
                IsFromCache = false,
            };
            _valuations[info.Id] = raw;
            Interlocked.Increment(ref updated);
        });
        await Task.WhenAll(tasks);

        if (updated > 0)
        {
            _valuationFetchedAt = BeijingClock.Now;
            var ordered = GrowthIndexCatalog.All
                .Select(info => GetValuation(info.Id))
                .Where(x => x is not null)
                .Select(x => x!)
                .ToList();
            _cache.SaveGrowthValuations(new DividendValuationCache
            {
                Items = ordered,
                FetchedAt = _valuationFetchedAt,
            });
        }
        return failures;
    }

    private static IReadOnlyList<DividendMetricPoint> Include(
        IReadOnlyList<DividendMetricPoint>? fresh, IReadOnlyList<DividendMetricPoint>? cached) =>
        fresh is { Count: > 0 } ? fresh : cached ?? [];

    private static DateTime? LastDate(IReadOnlyList<DividendMetricPoint> series) =>
        series.Count > 0 ? series[^1].Date : null;

    private void ApplyValuationNotice(int failures)
    {
        var total = GrowthIndexCatalog.All.Count(info => !string.IsNullOrWhiteSpace(info.EfIndexCode));
        if (failures <= 0)
        {
            _valuationNotice = null;
            return;
        }
        _valuationNotice = _valuations.Count == 0 || failures >= total
            ? "成长估值数据暂未更新成功，估值板块与成长温度计暂缺数据，稍后会自动重试。"
            : $"有 {failures} 只成长指数估值暂未更新成功，已保留最近一次可用的数据。";
    }

    private void MarkValuationCached(string indexId)
    {
        if (_valuations.TryGetValue(indexId, out var old) && !old.IsFromCache)
            _valuations[indexId] = old with { IsFromCache = true };
    }

    private static DateTime? MaxDate(params DateTime?[] dates)
    {
        DateTime? max = null;
        foreach (var d in dates)
            if (d is not null && (max is null || d.Value > max.Value)) max = d.Value;
        return max;
    }

    private async Task<int> RefreshQuotesCoreAsync(bool includeIntraday)
    {
        var infos = GrowthIndexCatalog.All;
        var quotes = await _quoteClient.GetQuotesAsync(infos);
        var byId = quotes.ToDictionary(x => x.IndexId, StringComparer.Ordinal);
        var failures = 0;
        foreach (var info in infos)
        {
            if (byId.TryGetValue(info.Id, out var quote)) _quotes[info.Id] = quote;
            else failures++;
        }
        _quotesFetchedAt = BeijingClock.Now;
        if (includeIntraday) await RefreshIntradayCoreAsync();
        return failures;
    }

    private async Task RefreshIntradayCoreAsync()
    {
        var series = await _quoteClient.GetIntradayAsync(GrowthIndexCatalog.All);
        foreach (var item in series) _intraday[item.IndexId] = item;
        _intradayFetchedAt = BeijingClock.Now;
        _intradayFetchedUtc = DateTime.UtcNow;
    }

    private void ApplyHistoryNotice(int failures)
    {
        if (failures <= 0)
        {
            _historyNotice = null;
            if (_series.Count > 0) _error = null;
            return;
        }
        if (_series.Count > 0)
        {
            _historyNotice = failures >= GrowthIndexCatalog.All.Count
                ? "成长指数暂未更新成功，当前展示最近一次可用的缓存数据。"
                : $"有 {failures} 只成长指数未更新成功，已保留最近一次可用数据。";
        }
        else if (_quotes.Count > 0)
        {
            _historyNotice = "成长指数历史走势暂未更新成功，当前展示实时行情。";
        }
        else
        {
            _historyNotice = null;
            _error = "成长指数数据暂时不可用，请检查网络后点击右上角“刷新行情”重试。";
        }
    }

    private void ApplyQuoteNotice(int failures)
    {
        var total = GrowthIndexCatalog.All.Count(x => x.QuoteProvider != DividendQuoteProvider.None);
        if (failures <= 0)
        {
            _quoteNotice = null;
            _error = null;
            return;
        }
        _quoteNotice = failures >= total
            ? "成长指数实时行情暂未更新，当前展示最近一次可用的数据。"
            : $"有 {failures} 只成长指数实时行情暂未更新，已保留最近一次可用数据。";
    }

    private static IReadOnlyList<DividendIndexPoint> MergeIncremental(
        IReadOnlyList<DividendIndexPoint> existing,
        IReadOnlyList<DividendIndexPoint> fetched,
        DateTime requestStart)
    {
        var byDate = new Dictionary<DateTime, double>();
        foreach (var point in existing)
        {
            if (point.Date.Date < requestStart.Date) byDate[point.Date.Date] = point.Close;
        }
        foreach (var point in fetched) byDate[point.Date.Date] = point.Close;
        return byDate
            .OrderBy(x => x.Key)
            .Select(x => new DividendIndexPoint(x.Key, x.Value))
            .ToList();
    }

    private void MarkCached(string indexId)
    {
        if (_series.TryGetValue(indexId, out var old) && !old.IsFromCache)
            _series[indexId] = old with { IsFromCache = true };
    }

    private void RaiseState()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notice)));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
