using System.Windows.Input;
using System.Windows;
using BondWeather.App.Services;
using BondWeather.Core;

namespace BondWeather.App.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly MarketSession _marketSession;
    private readonly HistorySession _historySession;
    private readonly AppSettings _settings;
    private readonly CancellationTokenSource _clockCts = new();
    private readonly PageViewModelBase[] _pages;
    private int _selectedPageIndex;
    private string _clockText = "";
    private string _dateText = "";
    private string _sessionLabel = "";
    private bool _isTradingSession;
    private bool _autoRefresh;
    private DateTime _lastAutoRefreshUtc = DateTime.UtcNow;
    private bool _initializing;
    private bool _clockStarted;

    public MainViewModel(MarketSession marketSession, HistorySession historySession, AppSettings settings)
    {
        _marketSession = marketSession;
        _historySession = historySession;
        _settings = settings;
        _autoRefresh = settings.AutoRefresh;
        Estimate = new EstimateViewModel(marketSession);
        History = new HistoryViewModel(historySession);
        Drawdown = new DrawdownViewModel(historySession, settings);
        Market = new MarketViewModel(marketSession, Estimate, historySession, History, Drawdown);
        _pages = [Market];

        RefreshCommand = new AsyncRelayCommand(async () =>
        {
            await Task.WhenAll(CurrentPage.RefreshAsync(), History.RefreshAsync());
        });
        UpdateClock();
    }

    public MarketViewModel Market { get; }
    public EstimateViewModel Estimate { get; }
    public HistoryViewModel History { get; }
    public DrawdownViewModel Drawdown { get; }
    public ICommand RefreshCommand { get; }

    public PageViewModelBase CurrentPage => _pages[_selectedPageIndex];

    public int SelectedPageIndex
    {
        get => _selectedPageIndex;
        set
        {
            var index = Math.Clamp(value, 0, _pages.Length - 1);
            if (!SetProperty(ref _selectedPageIndex, index)) return;
            Raise(nameof(CurrentPage));
            Raise(nameof(IsMarketPage));
        }
    }

    public bool IsMarketPage
    {
        get => SelectedPageIndex == 0;
        set { if (value) SelectedPageIndex = 0; }
    }

    public string ClockText { get => _clockText; private set => SetProperty(ref _clockText, value); }
    public string DateText { get => _dateText; private set => SetProperty(ref _dateText, value); }
    public string SessionLabel { get => _sessionLabel; private set => SetProperty(ref _sessionLabel, value); }
    public bool IsTradingSession { get => _isTradingSession; private set => SetProperty(ref _isTradingSession, value); }

    public bool AutoRefresh
    {
        get => _autoRefresh;
        set
        {
            if (!SetProperty(ref _autoRefresh, value)) return;
            _settings.AutoRefresh = value;
            _settings.Save();
            _lastAutoRefreshUtc = DateTime.UtcNow;
        }
    }

    public async Task InitializeAsync()
    {
        if (_initializing) return;
        _initializing = true;
        _lastAutoRefreshUtc = DateTime.UtcNow;
        try
        {
            await Task.WhenAll(_marketSession.RefreshAsync(false), _historySession.RefreshAllAsync());
        }
        finally
        {
            _initializing = false;
        }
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
                if (!AutoRefresh || CurrentPage.IsBusy || _initializing) continue;
                if (SelectedPageIndex != 0) continue;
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
