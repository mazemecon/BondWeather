using System.Windows.Input;
using System.Windows;
using BondWeather.App.Services;
using BondWeather.Core;

namespace BondWeather.App.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    public const string BondSectionKey = "bond";
    public const string DividendSectionKey = "dividend";
    public const string GoldSectionKey = "gold";
    public const string GrowthSectionKey = "growth";

    private static readonly TimeSpan AutoRefreshInterval = TimeSpan.FromSeconds(60);
    // Official bond wealth indices and dividend daily histories are published once
    // a day; polling them every 3 hours is enough to pick up new values.
    private static readonly TimeSpan HistoryRefreshInterval = TimeSpan.FromHours(3);

    private readonly MarketSession _marketSession;
    private readonly HistorySession _historySession;
    private readonly CancellationTokenSource _clockCts = new();
    private PageViewModelBase _currentPage;
    private string _clockText = "";
    private string _dateText = "";
    private string _sessionLabel = "";
    private bool _isTradingSession;
    private DateTime _lastAutoRefreshUtc = DateTime.UtcNow;
    private DateTime _lastBondHistoryUtc = DateTime.UtcNow;
    private DateTime _lastDividendHistoryUtc = DateTime.UtcNow;
    private DateTime _lastGoldHistoryUtc = DateTime.UtcNow;
    private DateTime _lastGrowthHistoryUtc = DateTime.UtcNow;
    private bool _initializing;
    private bool _clockStarted;

    public MainViewModel(MarketSession marketSession, HistorySession historySession,
        ValuationSession valuationSession, DividendSession dividendSession, GoldSession goldSession,
        GrowthSession growthSession, AppSettings settings)
    {
        _marketSession = marketSession;
        _historySession = historySession;
        Estimate = new EstimateViewModel(marketSession);
        History = new HistoryViewModel(historySession);
        Drawdown = new DrawdownViewModel(historySession, settings);
        Valuation = new ValuationViewModel(valuationSession, settings);
        Dividend = new DividendViewModel(dividendSession, settings);
        Gold = new GoldViewModel(goldSession, settings);
        Growth = new GrowthViewModel(growthSession, settings);
        Market = new MarketViewModel(marketSession, Estimate, historySession, History, Drawdown, Valuation);
        _currentPage = Market;

        SelectSectionCommand = new RelayCommand(p =>
        {
            if (p is string key) _ = SelectSectionAsync(key);
        });
        RefreshCommand = new AsyncRelayCommand(async () =>
        {
            if (IsDividendSection)
            {
                await Dividend.RefreshAsync();
                _lastDividendHistoryUtc = DateTime.UtcNow;
                return;
            }
            if (IsGoldSection)
            {
                await Gold.RefreshAsync();
                _lastGoldHistoryUtc = DateTime.UtcNow;
                return;
            }
            if (IsGrowthSection)
            {
                await Growth.RefreshAsync();
                _lastGrowthHistoryUtc = DateTime.UtcNow;
                return;
            }
            await Task.WhenAll(Market.RefreshAsync(), History.RefreshAsync(), Valuation.RefreshAsync());
            _lastBondHistoryUtc = DateTime.UtcNow;
        });
        UpdateClock();
    }

    public MarketViewModel Market { get; }
    public EstimateViewModel Estimate { get; }
    public HistoryViewModel History { get; }
    public DrawdownViewModel Drawdown { get; }
    public ValuationViewModel Valuation { get; }
    public DividendViewModel Dividend { get; }
    public GoldViewModel Gold { get; }
    public GrowthViewModel Growth { get; }
    public ICommand SelectSectionCommand { get; }
    public ICommand RefreshCommand { get; }

    public PageViewModelBase CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (!SetProperty(ref _currentPage, value)) return;
            Raise(nameof(IsBondSection));
            Raise(nameof(IsDividendSection));
            Raise(nameof(IsGoldSection));
            Raise(nameof(IsGrowthSection));
            Raise(nameof(WorkspaceTitle));
            Raise(nameof(WorkspaceTagline));
            Raise(nameof(RefreshButtonText));
            Raise(nameof(FooterHint));
        }
    }

    public bool IsBondSection => ReferenceEquals(CurrentPage, Market);
    public bool IsDividendSection => ReferenceEquals(CurrentPage, Dividend);
    public bool IsGoldSection => ReferenceEquals(CurrentPage, Gold);
    public bool IsGrowthSection => ReferenceEquals(CurrentPage, Growth);
    public string WorkspaceTitle => IsGrowthSection ? "成长研究工作台"
        : IsGoldSection ? "黄金研究工作台" : IsDividendSection ? "红利研究工作台" : "债券研究工作台";
    public string WorkspaceTagline => IsGrowthSection ? "成长指数 · 走势 · 估值 · 温度计"
        : IsGoldSection ? "金价 · 估值 · 温度计"
        : IsDividendSection ? "红利低波 · 走势 · 估值 · 温度计" : "真实成交驱动";
    public string RefreshButtonText => "↻  刷新行情";
    public string FooterHint => "实时行情每 60 秒自动刷新一次";

    public string ClockText { get => _clockText; private set => SetProperty(ref _clockText, value); }
    public string DateText { get => _dateText; private set => SetProperty(ref _dateText, value); }
    public string SessionLabel { get => _sessionLabel; private set => SetProperty(ref _sessionLabel, value); }
    public bool IsTradingSession { get => _isTradingSession; private set => SetProperty(ref _isTradingSession, value); }

    /// <summary>
    /// Switch the main workspace between the bond, dividend and gold pages.
    /// The dividend and gold pages load their data the first time they are opened.
    /// </summary>
    public Task SelectSectionAsync(string key)
    {
        if (string.Equals(key, DividendSectionKey, StringComparison.OrdinalIgnoreCase))
        {
            if (!IsDividendSection)
            {
                CurrentPage = Dividend;
                _lastAutoRefreshUtc = DateTime.UtcNow;
            }
            _lastDividendHistoryUtc = DateTime.UtcNow;
            return Dividend.EnsureLoadedAsync();
        }
        if (string.Equals(key, GoldSectionKey, StringComparison.OrdinalIgnoreCase))
        {
            if (!IsGoldSection)
            {
                CurrentPage = Gold;
                _lastAutoRefreshUtc = DateTime.UtcNow;
            }
            _lastGoldHistoryUtc = DateTime.UtcNow;
            return Gold.EnsureLoadedAsync();
        }
        if (string.Equals(key, GrowthSectionKey, StringComparison.OrdinalIgnoreCase))
        {
            if (!IsGrowthSection)
            {
                CurrentPage = Growth;
                _lastAutoRefreshUtc = DateTime.UtcNow;
            }
            _lastGrowthHistoryUtc = DateTime.UtcNow;
            return Growth.EnsureLoadedAsync();
        }
        if (!IsBondSection)
        {
            CurrentPage = Market;
            _lastAutoRefreshUtc = DateTime.UtcNow;
        }
        return Task.CompletedTask;
    }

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
            _lastBondHistoryUtc = DateTime.UtcNow;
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
                if (!CurrentPage.SupportsAutoRefresh) continue;
                var now = DateTime.UtcNow;

                // The three official bond wealth indices are end-of-day data, so they
                // are refreshed every 3 hours instead of on the 60-second quote loop.
                if (IsBondSection && !_historySession.IsBusy && now - _lastBondHistoryUtc >= HistoryRefreshInterval)
                {
                    _lastBondHistoryUtc = now;
                    _ = _historySession.RefreshIndicesAsync();
                }
                // Dividend daily histories follow the same 3-hour cadence; the
                // real-time quotes below keep the cards moving every 60 seconds.
                if (IsDividendSection && now - _lastDividendHistoryUtc >= HistoryRefreshInterval)
                {
                    _lastDividendHistoryUtc = now;
                    _ = Dividend.RefreshHistoryAsync();
                }
                // Gold daily history and the macro valuation series are published daily;
                // the 60-second loop below only polls the intraday gold quote.
                if (IsGoldSection && now - _lastGoldHistoryUtc >= HistoryRefreshInterval)
                {
                    _lastGoldHistoryUtc = now;
                    _ = Gold.RefreshHistoryAsync();
                }
                // Growth daily histories / valuation inputs follow the same 3-hour cadence
                // as the dividend and gold pages; the 60-second loop only polls quotes.
                if (IsGrowthSection && now - _lastGrowthHistoryUtc >= HistoryRefreshInterval)
                {
                    _lastGrowthHistoryUtc = now;
                    _ = Growth.RefreshHistoryAsync();
                }

                if (now - _lastAutoRefreshUtc < AutoRefreshInterval) continue;
                _lastAutoRefreshUtc = now;
                _ = AutoRefreshActivePageAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        App.TraceDiag("clock loop ended");
    }

    /// <summary>
    /// The 60-second loop refreshes live market data only: the real-time bond
    /// snapshot on the bond page, and the six real-time dividend quotes (plus
    /// minute bars when 分时 is selected) on the dividend page. Daily official
    /// series are handled by the separate 3-hour cadence above.
    /// </summary>
    private Task AutoRefreshActivePageAsync()
    {
        if (IsGoldSection) return Gold.AutoRefreshAsync();
        if (IsGrowthSection) return Growth.AutoRefreshAsync();
        if (IsDividendSection) return Dividend.AutoRefreshAsync();
        return Market.RefreshAsync();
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
