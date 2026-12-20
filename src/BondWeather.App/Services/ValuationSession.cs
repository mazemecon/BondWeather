using System.ComponentModel;
using BondWeather.Core;
using BondWeather.Core.Analytics;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>
/// Loads and caches the raw series behind the valuation page: ChinaBond treasury
/// 1Y/5Y/10Y and AAA MTN 5Y curve yields, plus CSI 300 daily close and PE.
/// </summary>
public sealed class ValuationSession : INotifyPropertyChanged
{
    // Daily CSI 300 PE from CSIndex starts in June 2011, and all curve series are
    // loaded from the same point so the thermometer history has a full 5-year
    // look-back from 2016-06 onwards.
    private static readonly DateTime LongHistoryStart = new(2011, 6, 1);

    private readonly ChinaBondClient _bondClient;
    private readonly CsIndexClient _equityClient;
    private readonly CacheService _cache;
    private readonly HistorySession _historySession;
    private ValuationInputs _inputs;
    private bool _isBusy;
    private string? _error;
    private string? _notice;

    public ValuationSession(ChinaBondClient bondClient, CsIndexClient equityClient, CacheService cache,
        HistorySession historySession)
    {
        _bondClient = bondClient;
        _equityClient = equityClient;
        _cache = cache;
        _historySession = historySession;
        _inputs = cache.LoadValuationInputs() ?? new ValuationInputs();
    }

    public ValuationInputs Inputs => _inputs;
    public bool IsBusy => _isBusy;
    public string? Error => _error;
    public string? Notice => _notice;
    public bool IsFromCache => _inputs.IsFromCache;
    public DateTime FetchedAt => _inputs.FetchedAt;

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task RefreshAllAsync()
    {
        if (_isBusy) return;
        _isBusy = true;
        _error = null;
        _notice = null;
        RaiseState();

        var today = BeijingClock.Now.Date;
        var previous = _inputs;
        var failures = 0;

        async Task<List<T>> LoadSeriesAsync<T>(Func<Task<IReadOnlyList<T>>> fetch, List<T> fallback)
        {
            try
            {
                var fresh = (await fetch()).ToList();
                if (fresh.Count == 0)
                {
                    Interlocked.Increment(ref failures);
                    return fallback;
                }
                return fresh;
            }
            catch
            {
                Interlocked.Increment(ref failures);
                return fallback;
            }
        }

        // The 10Y treasury history is already loaded (2006->today) by HistorySession for
        // the drawdown/yield chart, so reuse it instead of issuing 16 more curve requests.
        var reuseHistory10Y = _historySession.TenYearYields.Count > 0;
        var treasury10Task = reuseHistory10Y
            ? Task.FromResult(_historySession.TenYearYields
                .Select(p => new CurveYieldPoint(p.Date, p.YieldPct)).ToList())
            : LoadSeriesAsync(
                () => _bondClient.GetYieldHistoryAsync(YieldCurveKeys.Treasury, 10, LongHistoryStart, today), previous.Treasury10Y);
        var treasury1Task = LoadSeriesAsync(
            () => _bondClient.GetYieldHistoryAsync(YieldCurveKeys.Treasury, 1, LongHistoryStart, today), previous.Treasury1Y);
        var treasury5Task = LoadSeriesAsync(
            () => _bondClient.GetYieldHistoryAsync(YieldCurveKeys.Treasury, 5, LongHistoryStart, today), previous.Treasury5Y);
        var aaa5Task = LoadSeriesAsync(
            () => _bondClient.GetYieldHistoryAsync(YieldCurveKeys.MtnAaa, 5, LongHistoryStart, today), previous.AaaMtn5Y);
        var csi300Task = LoadSeriesAsync(
            () => _equityClient.GetCsi300ValuationAsync(LongHistoryStart, today), previous.Csi300);
        await Task.WhenAll(treasury10Task, treasury1Task, treasury5Task, aaa5Task, csi300Task);

        var next = new ValuationInputs
        {
            FetchedAt = BeijingClock.Now,
            Treasury10Y = await treasury10Task,
            Treasury1Y = await treasury1Task,
            Treasury5Y = await treasury5Task,
            AaaMtn5Y = await aaa5Task,
            Csi300 = await csi300Task,
        };
        var hasAny = next.Treasury10Y.Count > 0 || next.Csi300.Count > 0;
        var totalChecks = reuseHistory10Y ? 4 : 5;
        next.IsFromCache = failures >= totalChecks && hasAny;
        if (failures > 0)
        {
            if (hasAny)
            {
                _notice = failures >= totalChecks
                    ? "估值数据暂未更新成功，当前展示最近一次可用的缓存数据。"
                    : $"部分估值数据未更新成功（{failures}/{totalChecks} 项），已沿用最近一次可用数据。";
            }
            else
            {
                _error = "估值数据暂时不可用，请检查网络后点击右上角“刷新行情”重试。";
            }
        }
        if (hasAny && failures < totalChecks)
            _cache.SaveValuationInputs(next);
        _inputs = next;
        _isBusy = false;
        RaiseState();
    }

    private void RaiseState()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
