using System.ComponentModel;
using System.Net.Http;
using System.Windows.Threading;
using BondWeather.Core;
using BondWeather.Core.Analytics;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>
/// Shared live-market state. The market page always follows the latest snapshot;
/// the egg estimator keeps a separate cutoff-aware snapshot so it does not move
/// after 17:00 on a trading day or at weekends.
/// </summary>
public sealed class MarketSession : INotifyPropertyChanged, IDisposable
{
    private readonly MarketService _service;
    private readonly CacheService _cache;
    private readonly ChinaBondClient _bondClient;
    private readonly Dispatcher _uiDispatcher;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private MarketSnapshot? _snapshot;
    private MarketAnalysis? _analysis;
    private EstimateState? _estimateState;
    private MarketAnalysis? _estimateAnalysis;
    private YieldCurveShiftSet? _curveShifts;
    private int _enriching;
    private bool _isBusy;
    private string? _error;

    public MarketSession(MarketService service, CacheService cache, ChinaBondClient bondClient)
    {
        _service = service;
        _cache = cache;
        _bondClient = bondClient;
        _uiDispatcher = Dispatcher.CurrentDispatcher;
        LoadCache();
    }

    public MarketAnalysis? Analysis => _analysis;
    public MarketAnalysis? EstimateAnalysis => _estimateAnalysis;
    public MarketSnapshot? Snapshot => _snapshot;
    public bool IsBusy => _isBusy;
    public string? Error => _error;
    public bool IsEnriching => Volatile.Read(ref _enriching) != 0;

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Cutoff status evaluated against the current Beijing clock.</summary>
    public string EstimateStatusText => EstimateCutoffPolicy.StatusText(
        BeijingClock.Now,
        _estimateState?.Snapshot.SourceTime,
        _snapshot?.SourceTime);

    public async Task RefreshAsync(bool userInitiated = true)
    {
        if (!await _refreshGate.WaitAsync(0)) return;
        _isBusy = true;
        RaiseState();
        try
        {
            var snapshot = await _service.GetSnapshotAsync(_lifetime.Token);
            _snapshot = snapshot;
            await EnsureCurveShiftsAsync(snapshot);
            _analysis = MarketAnalyzer.Analyze(snapshot, CurvesFor(snapshot));
            _cache.SaveMarketSnapshot(snapshot);
            _error = null;

            // The NAV estimate only follows a live snapshot while it can still be
            // today's pre-17:00 print. After 17:00 (or on a weekend) it stays frozen.
            var now = BeijingClock.Now;
            if (EstimateCutoffPolicy.ShouldReplace(
                    now, snapshot.SourceTime, _estimateState?.Snapshot.SourceTime))
            {
                var curves = CurvesFor(snapshot);
                _estimateState = new EstimateState(snapshot, now, curves);
                _estimateAnalysis = MarketAnalyzer.Analyze(snapshot, curves);
                _cache.SaveEstimateState(_estimateState);
            }
            else if (_estimateState is not null && _estimateState.CurveShifts is null &&
                     CurvesFor(_estimateState.Snapshot) is { } matchingCurves)
            {
                // Upgrade path: an estimate frozen by v1.3.0 has no curve input yet.
                // Attach today's official curve shifts without changing its snapshot.
                _estimateState = _estimateState with { CurveShifts = matchingCurves };
                _estimateAnalysis = MarketAnalyzer.Analyze(_estimateState.Snapshot, matchingCurves);
                _cache.SaveEstimateState(_estimateState);
            }

            RaiseChanged();
            if (snapshot.Bonds.Any(x => !x.IsClassified) || snapshot.Notice is not null ||
                _estimateState?.Snapshot.Bonds.Any(x => !x.IsClassified) == true)
                StartEnrichment(snapshot);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _error = $"实时行情未更新：{FriendlyError(ex)}";
            if (_snapshot is not null)
            {
                var notice = _snapshot.IsFromCache
                    ? "当前展示上次缓存，网络恢复后点“刷新行情”重试。"
                    : "当前展示上一次成功获取的行情。";
                _analysis = MarketAnalyzer.Analyze(_snapshot with { IsFromCache = true, Notice = notice });
                RaiseChanged();
            }
        }
        finally
        {
            _isBusy = false;
            RaiseState();
            _refreshGate.Release();
        }
    }

    private void StartEnrichment(MarketSnapshot snapshot)
    {
        if (Interlocked.CompareExchange(ref _enriching, 1, 0) != 0) return;
        _ = Task.Run(async () =>
        {
            var added = 0;
            try
            {
                added = await _service.EnrichMissingAsync(snapshot, 240, _lifetime.Token);
                if (added <= 0) return;
                var current = _snapshot;
                if (current is not null)
                {
                    var rebuilt = _service.Reclassify(current);
                    _snapshot = rebuilt;
                    _analysis = MarketAnalyzer.Analyze(rebuilt, CurvesFor(rebuilt));
                    _cache.SaveMarketSnapshot(rebuilt);
                }
                if (_estimateState is not null)
                {
                    // Reclassify the frozen estimate snapshot without changing its
                    // source timestamp or replacing it with a newer market print.
                    var rebuiltEstimate = _service.Reclassify(_estimateState.Snapshot);
                    _estimateState = _estimateState with { Snapshot = rebuiltEstimate };
                    _estimateAnalysis = MarketAnalyzer.Analyze(rebuiltEstimate, _estimateState.CurveShifts);
                    _cache.SaveEstimateState(_estimateState);
                }
                RaiseChanged();
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
            }
            catch
            {
                // New-bond enrichment is best-effort; the next refresh retries.
            }
            finally
            {
                Interlocked.Exchange(ref _enriching, 0);
                if (!_lifetime.IsCancellationRequested)
                {
                    RaiseState();
                    if (added > 0 && (_snapshot?.Bonds.Any(x => !x.IsClassified) == true ||
                                      _estimateState?.Snapshot.Bonds.Any(x => !x.IsClassified) == true))
                        StartEnrichment(_snapshot!);
                }
            }
        });
    }

    private void LoadCache()
    {
        var cached = _cache.LoadMarketSnapshot();
        if (cached is null) return;
        _snapshot = cached with
        {
            Notice = "当前展示上次缓存的行情快照，正在获取最新数据…",
        };
        _curveShifts = _cache.LoadYieldCurves();
        _analysis = MarketAnalyzer.Analyze(_snapshot, CurvesFor(_snapshot));

        var cachedEstimate = _cache.LoadEstimateState();
        if (cachedEstimate is not null)
        {
            _estimateState = cachedEstimate;
            _estimateAnalysis = MarketAnalyzer.Analyze(cachedEstimate.Snapshot, cachedEstimate.CurveShifts);
        }
        else
        {
            // First run after upgrading from a build without an estimate state:
            // show the known market cache until the first live refresh decides
            // whether it belongs to the current cutoff window.
            _estimateState = new EstimateState(cached, cached.FetchedAt);
            _estimateAnalysis = MarketAnalyzer.Analyze(cached, CurvesFor(cached));
        }
    }

    private async Task EnsureCurveShiftsAsync(MarketSnapshot snapshot)
    {
        var sourceDate = snapshot.SourceTime.Date;
        if (_curveShifts?.AsOfDate.Date == sourceDate) return;
        try
        {
            var fetched = await _bondClient.GetYieldCurveShiftsAsync(sourceDate, _lifetime.Token);
            if (fetched is not null && fetched.AsOfDate.Date == sourceDate)
            {
                _curveShifts = fetched;
                _cache.SaveYieldCurves(fetched);
            }
            else if (_curveShifts?.AsOfDate.Date != sourceDate)
            {
                _curveShifts = null;
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // The official curve may not be published yet. Keep the market view
            // alive and let the estimator use its bond-level fallback.
            if (_curveShifts?.AsOfDate.Date != sourceDate) _curveShifts = null;
        }
    }

    private YieldCurveShiftSet? CurvesFor(MarketSnapshot snapshot) =>
        _curveShifts is not null && _curveShifts.AsOfDate.Date == snapshot.SourceTime.Date
            ? _curveShifts
            : null;

    private void RaiseState()
    {
        if (!_uiDispatcher.CheckAccess())
        {
            _uiDispatcher.BeginInvoke(new Action(RaiseState));
            return;
        }
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnriching)));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void RaiseChanged()
    {
        if (!_uiDispatcher.CheckAccess())
        {
            _uiDispatcher.BeginInvoke(new Action(RaiseChanged));
            return;
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public static string FriendlyError(Exception ex) => ex switch
    {
        TaskCanceledException or TimeoutException => "请求超时，请检查网络后重试。",
        HttpRequestException => "无法连接数据源，请检查网络或稍后重试。",
        _ => "数据源暂时不可用，请稍后重试。",
    };

    public void Dispose()
    {
        App.TraceDiag("MarketSession.Dispose start");
        _lifetime.Cancel();
        _lifetime.Dispose();
        _refreshGate.Dispose();
        App.TraceDiag("MarketSession.Dispose end");
    }
}
