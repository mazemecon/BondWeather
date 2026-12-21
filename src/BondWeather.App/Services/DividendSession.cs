using System.Collections.Concurrent;
using System.ComponentModel;
using BondWeather.Core;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>
/// Loads and caches the daily close series, the intraday real-time quotes, the
/// minute series and the valuation inputs behind the dividend page. CSI indices
/// come from the official CSI index-perf endpoint; SPCLLHCP and HSSCSOY come from
/// the CNBC chart endpoint. Intraday quotes come from Xueqiu (five indices) and
/// CNBC (SPCLLHCP). Valuation inputs are the official CSI PE history (four CSI
/// indices) plus the FundDB PB / dividend-yield snapshot (H30269, 930955). Each
/// index is cached independently so a single failing source never blanks the rest.
/// </summary>
public sealed class DividendSession : INotifyPropertyChanged
{
    // CSI index-perf returns the full daily history back to 2012 in a single
    // request; that covers the 近10年 and 全部 detail ranges. CNBC only serves about
    // three years of daily bars, so SPCLLHCP / HSSCSOY detail ranges beyond 3 years
    // show all available data.
    private static readonly DateTime HistoryStart = new(2012, 1, 1);

    // Once a full history is loaded, a refresh only asks for a short recent window
    // and merges it into the stored series. This keeps each poll small enough for
    // the rate-limited CSI endpoint.
    private const int IncrementalLookbackDays = 21;

    private readonly DividendIndexClient _client;
    private readonly DividendQuoteClient _quoteClient;
    private readonly FundDbValuationClient _valuationClient;
    private readonly CacheService _cache;
    private readonly Dictionary<string, DividendIndexSeries> _series = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DividendQuote> _quotes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DividendIntradaySeries> _intraday = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DividendValuationRaw> _valuations = new(StringComparer.Ordinal);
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

    public DividendSession(
        DividendIndexClient client,
        DividendQuoteClient quoteClient,
        FundDbValuationClient valuationClient,
        CacheService cache)
    {
        _client = client;
        _quoteClient = quoteClient;
        _valuationClient = valuationClient;
        _cache = cache;
        foreach (var info in DividendIndexCatalog.All)
        {
            var cached = _cache.LoadDividendSeries(info.Id);
            if (cached is { Points.Count: > 1 }) _series[info.Id] = cached;
        }
        var cachedValuations = _cache.LoadDividendValuations();
        if (cachedValuations is not null)
        {
            foreach (var item in cachedValuations.Items) _valuations[item.IndexId] = item;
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
    /// Light refresh for the 60-second loop: only the six real-time quotes (six
    /// small requests) plus, when the 分时 range is on screen, the minute series.
    /// Never touches the rate-limited CSI daily endpoint.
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

    /// <summary>Fetch the intraday minute series for the five Xueqiu-covered indices.</summary>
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

        var tasks = DividendIndexCatalog.All.Select(async info =>
        {
            try
            {
                var existing = GetSeries(info.Id);
                var hasHistory = existing is { Points.Count: > 1 };
                var requestStart = start;
                var incremental = false;
                if (hasHistory)
                {
                    // Only extend incrementally when the stored series already reaches back
                    // to the start of the available history. A shorter cache (e.g. the old
                    // 3-year window) is refetched in full once so 近5年 / 近10年 / 全部 work.
                    // CNBC never serves more than ~3 years, so its cache is always "full".
                    var cachedIsFull = info.Provider == DividendIndexProvider.Cnbc
                                       || existing!.FirstDate.Date <= HistoryStart.AddDays(60);
                    var lookbackStart = existing!.LastDate.Date.AddDays(-IncrementalLookbackDays);
                    if (cachedIsFull && lookbackStart > start)
                    {
                        requestStart = lookbackStart;
                        incremental = true;
                    }
                }

                var fetched = await _client.GetHistoryAsync(info, requestStart, today);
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
                _cache.SaveDividendSeries(series);
            }
            catch
            {
                Interlocked.Increment(ref failures);
                MarkCached(info.Id);
            }
        });
        await Task.WhenAll(tasks);
        return failures;
    }

    /// <summary>
    /// Refresh the valuation inputs: the official CSI PE history for the four CSI
    /// indices and the FundDB PB / dividend-yield snapshot for H30269 and 930955.
    /// When one source fails, the previously cached values for that field are kept.
    /// </summary>
    private async Task<int> RefreshValuationsCoreAsync()
    {
        var failures = 0;
        var updated = 0;
        var tasks = DividendIndexCatalog.All.Select(async info =>
        {
            var hasPeSource = info.Provider == DividendIndexProvider.CsIndex;
            var hasFundSource = !string.IsNullOrWhiteSpace(info.FundDbCode);
            if (!hasPeSource && !hasFundSource) return; // SPCLLHCP / HSSCSOY: no public valuation source

            var existing = GetValuation(info.Id);
            var peHistory = existing?.PeHistory ?? [];
            var peUpdated = false;
            var fundUpdated = false;
            DividendFundDbValuation? fund = null;

            if (hasPeSource)
            {
                try
                {
                    var fetched = await _client.GetPeHistoryAsync(info);
                    if (fetched.Count > 0)
                    {
                        peHistory = fetched;
                        peUpdated = true;
                    }
                }
                catch
                {
                    // Keep the cached PE history; counted as a failure only if nothing else updates.
                }
            }
            if (hasFundSource)
            {
                try
                {
                    fund = await _valuationClient.GetValuationAsync(info.FundDbCode);
                    if (fund is not null) fundUpdated = true;
                }
                catch
                {
                    // Keep the cached PB / dividend yield.
                }
            }

            if (!peUpdated && !fundUpdated)
            {
                Interlocked.Increment(ref failures);
                MarkValuationCached(info.Id);
                return;
            }

            var pe = peHistory.Count > 0 ? peHistory[^1] : null;
            var source = hasPeSource
                ? fundUpdated ? "中证指数（PE 历史） · 韭圈儿（PB / 股息率）" : "中证指数（PE 历史）"
                : "";
            var valuationDate = MaxDate(pe?.Date, fundUpdated ? fund?.UpdateDate : existing?.ValuationDate);
            var raw = new DividendValuationRaw
            {
                IndexId = info.Id,
                Pe = pe?.Pe ?? existing?.Pe,
                PeHistory = peHistory,
                Pb = fundUpdated ? fund?.Pb : existing?.Pb,
                PbPercentile = fundUpdated ? fund?.PbPercentile : existing?.PbPercentile,
                PbAverage = fundUpdated ? fund?.PbAverage : existing?.PbAverage,
                DividendYieldPct = fundUpdated ? fund?.DividendYieldPct : existing?.DividendYieldPct,
                DividendYieldPercentile = fundUpdated ? fund?.DividendYieldPercentile : existing?.DividendYieldPercentile,
                DividendYieldAverage = fundUpdated ? fund?.DividendYieldAverage : existing?.DividendYieldAverage,
                ValuationDate = valuationDate,
                Source = source,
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
            var ordered = DividendIndexCatalog.All
                .Select(info => GetValuation(info.Id))
                .Where(x => x is not null)
                .Select(x => x!)
                .ToList();
            _cache.SaveDividendValuations(new DividendValuationCache
            {
                Items = ordered,
                FetchedAt = _valuationFetchedAt,
            });
        }
        return failures;
    }

    private void ApplyValuationNotice(int failures)
    {
        var total = DividendIndexCatalog.All.Count(info =>
            info.Provider == DividendIndexProvider.CsIndex || !string.IsNullOrWhiteSpace(info.FundDbCode));
        if (failures <= 0)
        {
            _valuationNotice = null;
            return;
        }
        _valuationNotice = _valuations.Count == 0 || failures >= total
            ? "红利估值数据暂未更新成功，估值板块与红利温度计暂缺数据，稍后会自动重试。"
            : $"有 {failures} 只红利指数估值暂未更新成功，已保留最近一次可用的数据。";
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
        var infos = DividendIndexCatalog.All;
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
        var series = await _quoteClient.GetIntradayAsync(DividendIndexCatalog.All);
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
            _historyNotice = failures >= DividendIndexCatalog.All.Count
                ? "红利指数暂未更新成功，当前展示最近一次可用的缓存数据。"
                : $"有 {failures} 只红利指数未更新成功，已保留最近一次可用数据。";
        }
        else if (_quotes.Count > 0)
        {
            _historyNotice = "红利指数历史走势暂未更新成功，当前展示实时行情。";
        }
        else
        {
            _historyNotice = null;
            _error = "红利指数数据暂时不可用，请检查网络后点击右上角“刷新行情”重试。";
        }
    }

    private void ApplyQuoteNotice(int failures)
    {
        var total = DividendIndexCatalog.All.Count(x => x.QuoteProvider != DividendQuoteProvider.None);
        if (failures <= 0)
        {
            _quoteNotice = null;
            _error = null;
            return;
        }
        _quoteNotice = failures >= total
            ? "红利指数实时行情暂未更新，当前展示最近一次可用的数据。"
            : $"有 {failures} 只红利指数实时行情暂未更新，已保留最近一次可用数据。";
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
