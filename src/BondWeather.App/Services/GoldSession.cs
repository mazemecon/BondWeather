using System.ComponentModel;
using BondWeather.Core;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>
/// Loads and caches the gold page inputs: spot gold (新浪财经 XAU/USD) and 沪金主连
/// (新浪财经 AU0) daily + minute series, plus the three-layer valuation model's
/// raw series — US 10Y real yield (US Treasury), broad dollar index (Fed H.10),
/// WTI / COMEX copper (新浪财经), global central bank net gold demand (World Gold Council),
/// global geopolitical risk (Caldara &amp; Iacoviello GPR), US CPI (IMF),
/// global gold mine average AISC (WGC / Metals Focus), gold ETF monthly net flow
/// (SPDR GLD) and CFTC gold net long (Tradingster).
/// Each source is fetched and cached independently so one failing endpoint never
/// blanks the rest; the previously cached series are kept for that source.
/// </summary>
public sealed class GoldSession : INotifyPropertyChanged
{
    // 12 history sources (2 gold price + 10 macro/flow) + 2 intraday sources
    private const int TotalInputSources = 14;

    private readonly GoldDataClient _client;
    private readonly CacheService _cache;
    private readonly object _sync = new();
    private GoldInputs _inputs;
    private bool _isBusy;
    private bool _historyBusy;
    private bool _realtimeBusy;
    private string? _error;
    private string? _inputNotice;
    private string? _intradayNotice;
    private bool _hasLoadedOnce;

    public GoldSession(GoldDataClient client, CacheService cache)
    {
        _client = client;
        _cache = cache;
        _inputs = cache.LoadGoldInputs() ?? new GoldInputs();
    }

    public bool IsBusy => _isBusy || _historyBusy || _realtimeBusy;
    public string? Error => _error;
    public string? Notice => _inputNotice ?? _intradayNotice;
    public bool HasLoadedOnce => _hasLoadedOnce;
    public bool IsFromCache => _inputs.IsFromCache;
    public GoldInputs Inputs => _inputs;
    public DateTime FetchedAt => _inputs.FetchedAt;
    public static int SourceCount => TotalInputSources;

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Full refresh: daily histories, both intraday series and the valuation inputs.</summary>
    public async Task RefreshAllAsync(bool includeIntraday = true)
    {
        if (_isBusy) return;
        _isBusy = true;
        _error = null;
        _inputNotice = null;
        _intradayNotice = null;
        RaiseState();
        try
        {
            var inputsTask = RefreshInputsCoreAsync();
            var intradayTask = includeIntraday ? RefreshIntradayCoreAsync() : Task.FromResult((true, true));
            await Task.WhenAll(inputsTask, intradayTask);
            var (failures, updated) = inputsTask.Result;
            ApplyInputNotice(failures, updated);
            if (includeIntraday) ApplyIntradayNotice(intradayTask.Result.Item1, intradayTask.Result.Item2);
            _hasLoadedOnce = true;
        }
        finally
        {
            _isBusy = false;
            RaiseState();
        }
    }

    /// <summary>Refresh the daily histories and the valuation inputs (3-hour cadence).</summary>
    public async Task RefreshHistoryAsync()
    {
        if (_isBusy || _historyBusy) return;
        _historyBusy = true;
        RaiseState();
        try
        {
            var (failures, updated) = await RefreshInputsCoreAsync();
            ApplyInputNotice(failures, updated);
            var intraday = await RefreshIntradayCoreAsync();
            ApplyIntradayNotice(intraday.Item1, intraday.Item2);
            if (updated > 0) _hasLoadedOnce = true;
        }
        finally
        {
            _historyBusy = false;
            RaiseState();
        }
    }

    /// <summary>
    /// Light refresh for the 60-second loop: only the intraday quotes + minute series
    /// (two small requests). Daily histories and macro series stay on the 3-hour cadence.
    /// </summary>
    public async Task RefreshRealtimeAsync(bool includeIntraday = false)
    {
        if (_isBusy || _realtimeBusy) return;
        _realtimeBusy = true;
        RaiseState();
        try
        {
            if (includeIntraday || _inputs.Intraday.Count == 0)
            {
                var intraday = await RefreshIntradayCoreAsync();
                ApplyIntradayNotice(intraday.Item1, intraday.Item2);
            }
            _hasLoadedOnce = true;
        }
        finally
        {
            _realtimeBusy = false;
            RaiseState();
        }
    }

    private async Task<(int Failures, int Updated)> RefreshInputsCoreAsync()
    {
        var failures = 0;
        var updated = 0;
        var tasks = new List<Task>
        {
            FetchListAsync(() => _client.GetGoldDailyAsync(),
                list => { lock (_sync) _inputs.GoldDaily = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetShanghaiGoldDailyAsync(),
                list => { lock (_sync) _inputs.ShanghaiGoldDaily = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetUsRealYieldAsync(),
                list => { lock (_sync) _inputs.RealYield = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetDollarIndexAsync(),
                list => { lock (_sync) _inputs.DollarIndex = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetWtiOilAsync(),
                list => { lock (_sync) _inputs.WtiOil = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetCopperAsync(),
                list => { lock (_sync) _inputs.Copper = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetGlobalCentralBankDemandAsync(),
                list => { lock (_sync) _inputs.CentralBankDemand = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetGeopoliticalRiskAsync(),
                list => { lock (_sync) _inputs.GeopoliticalRisk = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetUsCpiAsync(),
                list => { lock (_sync) _inputs.UsCpi = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetGoldAiscAsync(),
                list => { lock (_sync) _inputs.Aisc = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetGoldEtfFlowAsync(),
                list => { lock (_sync) _inputs.EtfFlow = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
            FetchListAsync(() => _client.GetCftcGoldNetLongAsync(),
                list => { lock (_sync) _inputs.CftcNetLong = list; },
                () => Interlocked.Increment(ref failures),
                () => Interlocked.Increment(ref updated)),
        };
        await Task.WhenAll(tasks);

        if (updated > 0)
        {
            lock (_sync)
            {
                _inputs.FetchedAt = BeijingClock.Now;
                _inputs.IsFromCache = false;
                SaveLocked();
            }
        }
        else if (HasAnyInput())
        {
            lock (_sync) _inputs.IsFromCache = true;
        }
        return (failures, updated);
    }

    private async Task<(bool Spot, bool Shanghai)> RefreshIntradayCoreAsync()
    {
        var spot = FetchIntradayAsync(
            () => _client.GetGoldIntradayAsync(),
            (points, preClose) =>
            {
                lock (_sync)
                {
                    _inputs.Intraday = points;
                    if (preClose > 0) _inputs.IntradayPreClose = preClose;
                    SaveLocked();
                }
            });
        var shanghai = FetchIntradayAsync(
            () => _client.GetShanghaiGoldIntradayAsync(),
            (points, preClose) =>
            {
                lock (_sync)
                {
                    _inputs.ShanghaiIntraday = points;
                    if (preClose > 0) _inputs.ShanghaiIntradayPreClose = preClose;
                    SaveLocked();
                }
            });
        await Task.WhenAll(spot, shanghai);
        return (spot.Result, shanghai.Result);
    }

    private static async Task<bool> FetchIntradayAsync(
        Func<Task<(List<GoldIntradayPoint> Points, double PreClose)>> fetch,
        Action<List<GoldIntradayPoint>, double> apply)
    {
        try
        {
            var (points, preClose) = await fetch();
            if (points.Count == 0) return false;
            apply(points, preClose);
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }

    private static async Task FetchListAsync<T>(
        Func<Task<List<T>>> fetch,
        Action<List<T>> apply,
        Action onFail,
        Action onSuccess)
    {
        try
        {
            var list = await fetch();
            if (list.Count == 0)
            {
                onFail();
                return;
            }
            apply(list);
            onSuccess();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            onFail();
        }
    }

    private void SaveLocked()
    {
        try
        {
            _cache.SaveGoldInputs(_inputs);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A cache write failure must not break the live view.
        }
    }

    private bool HasAnyInput() =>
        _inputs.GoldDaily.Count > 0 || _inputs.ShanghaiGoldDaily.Count > 0
        || _inputs.RealYield.Count > 0 || _inputs.DollarIndex.Count > 0
        || _inputs.WtiOil.Count > 0 || _inputs.Copper.Count > 0
        || _inputs.CentralBankDemand.Count > 0 || _inputs.GeopoliticalRisk.Count > 0
        || _inputs.UsCpi.Count > 0 || _inputs.Aisc.Count > 0
        || _inputs.EtfFlow.Count > 0 || _inputs.CftcNetLong.Count > 0;

    private void ApplyInputNotice(int failures, int updated)
    {
        if (failures <= 0)
        {
            _inputNotice = null;
            _error = null;
            return;
        }
        if (updated > 0)
        {
            _inputNotice = $"有 {failures} 项黄金数据暂未更新成功，已保留最近一次可用的数据。";
            _error = null;
            return;
        }
        if (HasAnyInput())
        {
            _inputNotice = "黄金数据暂未更新成功，当前展示最近一次可用的缓存数据。";
            _error = null;
            return;
        }
        _inputNotice = null;
        _error = "黄金数据暂时不可用，请检查网络后点击右上角“刷新行情”重试。";
    }

    private void ApplyIntradayNotice(bool spotOk, bool shanghaiOk)
    {
        if (spotOk && shanghaiOk)
        {
            _intradayNotice = null;
            return;
        }
        var missing = !spotOk && !shanghaiOk
            ? "金价分时行情"
            : !spotOk ? "现货黄金分时行情" : "沪金主连分时行情";
        _intradayNotice = (_inputs.Intraday.Count > 0 || _inputs.ShanghaiIntraday.Count > 0)
            ? $"{missing}暂未更新成功，已保留最近一次可用的分时数据。"
            : (_inputs.GoldDaily.Count > 0 || _inputs.ShanghaiGoldDaily.Count > 0)
                ? $"{missing}暂未更新成功，当前展示最近一日收盘价。"
                : null;
    }

    private void RaiseState()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notice)));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
