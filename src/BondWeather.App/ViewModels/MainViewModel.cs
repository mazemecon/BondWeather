using System.Windows.Input;
using System.Windows;
using BondWeather.App.Services;
using BondWeather.Core;

namespace BondWeather.App.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly MarketSession _marketSession;
    private readonly HistorySession _historySession;
    private readonly CancellationTokenSource _clockCts = new();
    private string _clockText = "";
    private string _dateText = "";
    private string _sessionLabel = "";
    private bool _isTradingSession;
    private DateTime _lastAutoRefreshUtc = DateTime.UtcNow;
    private bool _initializing;
    private bool _clockStarted;

    public MainViewModel(MarketSession marketSession, HistorySession historySession,
        ValuationSession valuationSession, AppSettings settings)
    {
        _marketSession = marketSession;
        _historySession = historySession;
        Estimate = new EstimateViewModel(marketSession);
        History = new HistoryViewModel(historySession);
        Drawdown = new DrawdownViewModel(historySession, settings);
        Valuation = new ValuationViewModel(valuationSession);
        Market = new MarketViewModel(marketSession, Estimate, historySession, History, Drawdown, Valuation);

        RefreshCommand = new AsyncRelayCommand(async () =>
        {
            await Task.WhenAll(Market.RefreshAsync(), History.RefreshAsync(), Valuation.RefreshAsync());
        });
        UpdateClock();
    }

    public MarketViewModel Market { get; }
    public EstimateViewModel Estimate { get; }
    public HistoryViewModel History { get; }
    public DrawdownViewModel Drawdown { get; }
    public ValuationViewModel Valuation { get; }
    public ICommand RefreshCommand { get; }

    public PageViewModelBase CurrentPage => Market;

    public string ClockText { get => _clockText; private set => SetProperty(ref _clockText, value); }
    public string DateText { get => _dateText; private set => SetProperty(ref _dateText, value); }
    public string SessionLabel { get => _sessionLabel; private set => SetProperty(ref _sessionLabel, value); }
    public bool IsTradingSession { get => _isTradingSession; private set => SetProperty(ref _isTradingSession, value); }

    public async Task InitializeAsync()
    {
        if (_initializing) return;
        _initializing = true;
        _lastAutoRefreshUtc = DateTime.UtcNow;
        try
        {
            // Load market + official index history first; the valuation series fetch a
            // separate set of curve histories and should not compete with the primary feed.
            await Task.WhenAll(_marketSession.RefreshAsync(false), _historySession.RefreshAllAsync());
            await Valuation.RefreshAsync();
        }
        finally
        {
            _initializing = false;
        }
        _lastAutoRefreshUtc = DateTime.UtcNow;
        if (!_clockStarted)
        {
            _clockStarted = true;
            _ = RunClockLoopAsync(_clockCts.Token);
        }
    }

    private async Task RunClockLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(1000, ct);
                UpdateClock();
                // QA screenshot runs drive the window synchronously; skip background refreshes
                // so a refresh cannot replace bound collections mid-capture.
                if (Application.Current is App { ScreenshotDirectory: not null }) continue;
                if (CurrentPage.IsBusy || _initializing) continue;
                if ((DateTime.UtcNow - _lastAutoRefreshUtc).TotalSeconds < 60) continue;
                _lastAutoRefreshUtc = DateTime.UtcNow;
                _ = CurrentPage.RefreshAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        App.TraceDiag("clock loop ended");
    }

    private void UpdateClock()
    {
        var now = BeijingClock.Now;
        ClockText = now.ToString("HH:mm:ss");
        DateText = now.ToString("yyyy年M月d日");
        SessionLabel = BeijingClock.SessionLabel(now);
        IsTradingSession = SessionLabel == "交易时段";
        if (Application.Current is App { ScreenshotDirectory: not null } app)
            app.TraceQa("clock tick " + ClockText);
    }

    public void Dispose()
    {
        App.TraceDiag("MainViewModel.Dispose start");
        _clockCts.Cancel();
        _clockCts.Dispose();
        _marketSession.Dispose();
        App.TraceDiag("MainViewModel.Dispose end");
    }
}
