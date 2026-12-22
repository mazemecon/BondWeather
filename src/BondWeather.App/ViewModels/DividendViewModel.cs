using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Services;
using BondWeather.App.Ui;
using BondWeather.Core;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

/// <summary>One index card in the dividend trend section (name / code / latest level / trend chart).</summary>
public sealed class DividendIndexCardUi
{
    public required string IndexId { get; init; }
    public required string Name { get; init; }
    public required string FullName { get; init; }
    public required string Code { get; init; }
    public required string Market { get; init; }
    public required string SourceLabel { get; init; }
    public required IReadOnlyList<ChartPoint> ChartPoints { get; init; }
    /// <summary>Previous close drawn as a dashed reference line (分时 view); NaN hides it.</summary>
    public double BaselineValue { get; init; } = double.NaN;
    public required string LatestValueText { get; init; }
    public required string DailyText { get; init; }
    public required Brush DailyBrush { get; init; }
    public required string LatestDateText { get; init; }
    public required string RangeReturnText { get; init; }
    public required Brush RangeReturnBrush { get; init; }
    public required Brush Accent { get; init; }
    public required string RangeText { get; init; }
    public string RangeTitle { get; init; } = "区间";
    public required bool HasData { get; init; }
    public bool HasChart { get; init; } = true;
    public string ChartMessage { get; init; } = "";
    public bool IsFromCache { get; init; }
    public bool IsLive { get; init; }
    public required string Tooltip { get; init; }
    public string CodeAndMarket => $"{Code} · {Market}";
    public string StatusText => IsFromCache ? "缓存" : IsLive ? "实时" : "最新";

    // Detail popup extras (empty on the compact intraday cards).
    public string PeriodHighText { get; init; } = "--";
    public string PeriodLowText { get; init; } = "--";
    public string UpDaysText { get; init; } = "--";
    public string DownDaysText { get; init; } = "--";
    public string TradingDaysText { get; init; } = "--";
    public string SpanNote { get; init; } = "";
    public string DailyTitle { get; init; } = "当日涨跌";
    /// <summary>Calendar-day annualised return (CAGR) of the visible range; only shown for ranges of one year or more.</summary>
    public string AnnualizedReturnText { get; init; } = "--";
    public Brush AnnualizedReturnBrush { get; init; } = UiPalette.Muted;
    public string AnnualizedSubText { get; init; } = "按区间首尾点位折算 · 年化（CAGR）";
    /// <summary>False for ranges shorter than one year (分时 / 近1月 / 近3月 / 近6月): the card is hidden.</summary>
    public bool ShowAnnualized { get; init; }
    /// <summary>Number of stat cards to show in the detail popup (6 with 年化收益, 5 without).</summary>
    public int StatColumns => ShowAnnualized ? 6 : 5;
}

/// <summary>One metric cell of the valuation table.</summary>
public sealed class DividendValuationCellUi
{
    public required string MetricKey { get; init; }
    public required string Text { get; init; }
    public string SubText { get; init; } = "";
    public Brush TextBrush { get; init; } = UiPalette.Ink;
    public Brush Background { get; init; } = Brushes.Transparent;
    public string Tip { get; init; } = "";
    public bool HasValue { get; init; }
}

/// <summary>One index row of the valuation table: 股息率 / PE / PB / ROE / 股债利差 / 估值位置 / 年线偏离率.</summary>
public sealed class DividendValuationRowUi
{
    public required string IndexId { get; init; }
    public required string Name { get; init; }
    public required string Code { get; init; }
    public required DividendValuationCellUi CellDividendYield { get; init; }
    public required DividendValuationCellUi CellPe { get; init; }
    public required DividendValuationCellUi CellPb { get; init; }
    public required DividendValuationCellUi CellRoe { get; init; }
    public required DividendValuationCellUi CellSpread { get; init; }
    public required DividendValuationCellUi CellPosition { get; init; }
    public required DividendValuationCellUi CellMaDeviation { get; init; }
    public IReadOnlyList<DividendValuationCellUi> Cells =>
        [CellDividendYield, CellPe, CellPb, CellRoe, CellSpread, CellPosition, CellMaDeviation];
}

/// <summary>One indicator row inside the valuation-detail popup (percentile + curve).</summary>
public sealed class DividendValuationIndicatorUi
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    /// <summary>Short direction hint, e.g. "越高越冷".</summary>
    public required string DirectionHint { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string MedianText { get; init; }
    public required string Note { get; init; }
    public string SampleText { get; init; } = "";
    public required IReadOnlyList<ChartPoint> Points { get; init; }
    public required Brush Accent { get; init; }
    public bool HasValue { get; init; }
    public bool HasChart => Points.Count > 1;
    public string ChartMessage { get; init; } = "";
}

/// <summary>Valuation-detail popup content of one index: every indicator's percentile and history curve.</summary>
public sealed class DividendValuationDetailUi
{
    public required string IndexId { get; init; }
    public required string Name { get; init; }
    public required string FullName { get; init; }
    public required string CodeAndMarket { get; init; }
    public required string ValuationDateText { get; init; }
    public required string VerdictText { get; init; }
    public required Brush ZoneBrush { get; init; }
    public required IReadOnlyList<DividendValuationIndicatorUi> Indicators { get; init; }
    public string Footnote { get; init; } = "";
}

/// <summary>One indicator's contribution to the composite 红利温度计.</summary>
public sealed class DividendTemperatureComponentUi
{
    public required string Name { get; init; }
    public required string WeightText { get; init; }
    public required string ScoreText { get; init; }
    public required string ContributionText { get; init; }
    public required Brush BarBrush { get; init; }
    public double BarWidth { get; init; }
    public bool Available { get; init; }
}

/// <summary>One index's temperature card under the gauge: current temperature, zone and history curve.</summary>
public sealed class DividendTemperatureIndexUi
{
    public required string IndexId { get; init; }
    public required string Name { get; init; }
    public required string TempText { get; init; }
    public required string ZoneLabel { get; init; }
    public required Brush Brush { get; init; }
    public string Note { get; init; } = "";
    public bool HasValue { get; init; }
    /// <summary>Daily history of this index's temperature as chart points (Kind = DividendTemperature).</summary>
    public IReadOnlyList<ChartPoint> Points { get; init; } = [];
    public bool HasHistory => Points.Count > 1;
    public string HistoryText { get; init; } = "";
    public string ChartMessage { get; init; } = "暂无历史温度";
}

/// <summary>Popup content opened by clicking a temperature index card: this index's history.</summary>
public sealed class DividendTemperatureDetailUi
{
    public required string IndexId { get; init; }
    public required string Name { get; init; }
    public required string FullName { get; init; }
    public required string CodeAndMarket { get; init; }
    public required string TempText { get; init; }
    public required string ZoneLabel { get; init; }
    public required Brush ZoneBrush { get; init; }
    public required string VerdictText { get; init; }
    public required IReadOnlyList<ChartPoint> Points { get; init; }
    public bool HasChart => Points.Count > 1;
    public string ChartMessage { get; init; } = "暂无历史温度";
    public required string RangeText { get; init; }
    public required string StatsText { get; init; }
    public string Footnote { get; init; } = "";
}

/// <summary>
/// 红利 page. Three blocks: (1) 红利指数走势 — six compact intraday-only cards;
/// clicking a card opens the detail popup with the full daily history (分时 / 近1月
/// … 近10年 / 全部); (2) 估值板块 — dividend yield, PB, PE, equity-bond spread,
/// valuation percentile and 250-day-line deviation for the six indices; (3) 红利
/// 温度计 — the weighted 0-100 temperature built from those indicators. All maths
/// lives in <see cref="DividendAnalytics"/> and <see cref="DividendValuationAnalytics"/>;
/// this class only formats it.
/// </summary>
public sealed class DividendViewModel : PageViewModelBase
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly (string Key, string Label)[] DetailRangeDefs =
    [
        (DividendAnalytics.IntradayRangeKey, "分时"),
        ("1m", "近1月"), ("3m", "近3月"), ("6m", "近6月"),
        ("1y", "近1年"), ("3y", "近3年"), ("5y", "近5年"), ("10y", "近10年"), ("all", "全部"),
    ];

    // 估值详情弹窗的历史曲线观察区间：只过滤曲线展示范围，不改变分位、中位与温度。
    private static readonly (string Key, string Label, int Years)[] ValuationDetailRangeDefs =
    [
        ("1y", "近1年", 1), ("3y", "近3年", 3), ("5y", "近5年", 5), ("10y", "近10年", 10), ("all", "全部", 0),
    ];

    private readonly DividendSession _session;
    private readonly AppSettings _settings;
    private string _detailRangeKey = DividendAnalytics.DefaultRangeKey;
    private string? _detailIndexId;
    private bool _isDetailOpen;
    private DividendIndexCardUi? _detailCard;
    private IReadOnlyList<DividendIndexCardUi> _cards = [];
    private string _badgeText = "等待数据";
    private string _snapshotLine = "数据源快照  --";
    private string _fetchedLine = "本机快照  --";

    private IReadOnlyList<DividendValuationRowUi> _valuationRows = [];
    private bool _hasValuation;
    private string _valuationDateText = "估值数据载入中…";
    private string _valuationFetchText = "估值更新  --";
    private string _valuationSourceText = "";

    private string? _valuationDetailIndexId;
    private bool _isValuationDetailOpen;
    private DividendValuationDetailUi? _valuationDetail;
    private string _valuationDetailRangeKey = "all";

    private double _temperatureScore = double.NaN;
    private string _temperatureZoneLabel = "数据不足";
    private Brush _temperatureZoneBrush = UiPalette.Flat;
    private string _temperatureScoreText = "--";
    private string _temperatureVerdictText = "正在读取红利估值数据…";
    private IReadOnlyList<DividendTemperatureComponentUi> _temperatureComponents = [];
    private IReadOnlyList<DividendTemperatureIndexUi> _temperatureIndexes = [];
    private string _temperatureNote = "";
    private double _coldThreshold = 40;
    private IReadOnlyDictionary<string, DividendIndexTemperature> _temperatureById =
        new Dictionary<string, DividendIndexTemperature>();
    private string? _temperatureDetailIndexId;
    private bool _isTemperatureDetailOpen;
    private DividendTemperatureDetailUi? _temperatureDetail;
    private string _temperatureDetailRangeKey = "10y";

    public DividendViewModel(DividendSession session, AppSettings settings)
    {
        _session = session;
        _settings = settings;
        _coldThreshold = Math.Clamp(Math.Round(settings.DividendThermometerColdThreshold), 0, 100);
        Eyebrow = "DIVIDEND  ·  红利";
        Title = "红利";
        foreach (var (key, label) in DetailRangeDefs)
            DetailRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncDetailRangeOptions();
        foreach (var (key, label) in new[] { ("5y", "近5年"), ("10y", "近10年"), ("all", "全部") })
            TemperatureDetailRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncTemperatureDetailRangeOptions();
        foreach (var (key, label, _) in ValuationDetailRangeDefs)
            ValuationDetailRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncValuationDetailRangeOptions();
        OpenCardCommand = new RelayCommand(p =>
        {
            if (p is not string id || DividendIndexCatalog.All.All(x => x.Id != id)) return;
            _detailIndexId = id;
            IsDetailOpen = true;
            RebuildDetailCard();
        });
        CloseCardCommand = new RelayCommand(_ => IsDetailOpen = false);
        OpenValuationDetailCommand = new RelayCommand(p =>
        {
            if (p is not string id || DividendIndexCatalog.All.All(x => x.Id != id)) return;
            _valuationDetailIndexId = id;
            IsValuationDetailOpen = true;
            RebuildValuationDetail();
        });
        CloseValuationDetailCommand = new RelayCommand(_ => IsValuationDetailOpen = false);
        SelectValuationDetailRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _valuationDetailRangeKey) return;
            if (ValuationDetailRangeDefs.All(r => r.Key != key)) return;
            _valuationDetailRangeKey = key;
            SyncValuationDetailRangeOptions();
            RebuildValuationDetail();
        });
        OpenTemperatureDetailCommand = new RelayCommand(p =>
        {
            if (p is not string id || DividendIndexCatalog.All.All(x => x.Id != id)) return;
            _temperatureDetailIndexId = id;
            IsTemperatureDetailOpen = true;
            RebuildTemperatureDetail();
        });
        CloseTemperatureDetailCommand = new RelayCommand(_ => IsTemperatureDetailOpen = false);
        SelectTemperatureDetailRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _temperatureDetailRangeKey) return;
            if (TemperatureDetailRangeOptions.All(o => o.Key != key)) return;
            _temperatureDetailRangeKey = key;
            SyncTemperatureDetailRangeOptions();
            RebuildTemperatureDetail();
        });
        SelectDetailRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _detailRangeKey) return;
            if (DetailRangeDefs.All(r => r.Key != key)) return;
            _detailRangeKey = key;
            SyncDetailRangeOptions();
            RebuildDetailCard();
            if (key == DividendAnalytics.IntradayRangeKey) _ = _session.EnsureIntradayFreshAsync();
        });
        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync());
        _session.Changed += (_, _) => OnSessionChanged();
        OnSessionChanged();
    }

    public ObservableCollection<OptionUi> DetailRangeOptions { get; } = [];
    public ObservableCollection<OptionUi> TemperatureDetailRangeOptions { get; } = [];
    public ObservableCollection<OptionUi> ValuationDetailRangeOptions { get; } = [];
    public ICommand OpenCardCommand { get; }
    public ICommand CloseCardCommand { get; }
    public ICommand SelectDetailRangeCommand { get; }
    public ICommand OpenValuationDetailCommand { get; }
    public ICommand CloseValuationDetailCommand { get; }
    public ICommand SelectValuationDetailRangeCommand { get; }
    public ICommand OpenTemperatureDetailCommand { get; }
    public ICommand CloseTemperatureDetailCommand { get; }
    public ICommand SelectTemperatureDetailRangeCommand { get; }

    // ---- Block 1: intraday trend cards ----
    public IReadOnlyList<DividendIndexCardUi> Cards { get => _cards; private set => SetProperty(ref _cards, value); }
    public string BadgeText { get => _badgeText; private set => SetProperty(ref _badgeText, value); }
    public string SnapshotLine { get => _snapshotLine; private set => SetProperty(ref _snapshotLine, value); }
    public string FetchedLine { get => _fetchedLine; private set => SetProperty(ref _fetchedLine, value); }

    // ---- Detail popup ----
    public bool IsDetailOpen { get => _isDetailOpen; private set => SetProperty(ref _isDetailOpen, value); }
    public DividendIndexCardUi? DetailCard { get => _detailCard; private set => SetProperty(ref _detailCard, value); }
    public string DetailRangeLabel => DetailRangeDefs.FirstOrDefault(r => r.Key == _detailRangeKey).Label ?? "近1年";

    // ---- Block 2: valuation table ----
    public IReadOnlyList<DividendValuationRowUi> ValuationRows { get => _valuationRows; private set => SetProperty(ref _valuationRows, value); }
    public bool HasValuation { get => _hasValuation; private set => SetProperty(ref _hasValuation, value); }
    public string ValuationDateText { get => _valuationDateText; private set => SetProperty(ref _valuationDateText, value); }
    public string ValuationFetchText { get => _valuationFetchText; private set => SetProperty(ref _valuationFetchText, value); }
    public string ValuationSourceText { get => _valuationSourceText; private set => SetProperty(ref _valuationSourceText, value); }

    // ---- Valuation detail popup (click a valuation row) ----
    public bool IsValuationDetailOpen { get => _isValuationDetailOpen; private set => SetProperty(ref _isValuationDetailOpen, value); }
    public DividendValuationDetailUi? ValuationDetail { get => _valuationDetail; private set => SetProperty(ref _valuationDetail, value); }

    // ---- Block 3: dividend thermometer ----
    public double TemperatureScore { get => _temperatureScore; private set => SetProperty(ref _temperatureScore, value); }
    public string TemperatureZoneLabel { get => _temperatureZoneLabel; private set => SetProperty(ref _temperatureZoneLabel, value); }
    public Brush TemperatureZoneBrush { get => _temperatureZoneBrush; private set => SetProperty(ref _temperatureZoneBrush, value); }
    public string TemperatureScoreText { get => _temperatureScoreText; private set => SetProperty(ref _temperatureScoreText, value); }
    public string TemperatureVerdictText { get => _temperatureVerdictText; private set => SetProperty(ref _temperatureVerdictText, value); }
    public IReadOnlyList<DividendTemperatureComponentUi> TemperatureComponents { get => _temperatureComponents; private set => SetProperty(ref _temperatureComponents, value); }
    public IReadOnlyList<DividendTemperatureIndexUi> TemperatureIndexes { get => _temperatureIndexes; private set => SetProperty(ref _temperatureIndexes, value); }
    public string TemperatureNote { get => _temperatureNote; private set => SetProperty(ref _temperatureNote, value); }

    /// <summary>User-defined cold threshold (0-100°): below it the gauge arc and history curves are blue.</summary>
    public double ColdThreshold
    {
        get => _coldThreshold;
        set
        {
            var clamped = Math.Clamp(Math.Round(value), 0, 100);
            if (!SetProperty(ref _coldThreshold, clamped)) return;
            Raise(nameof(ColdThresholdText));
            _settings.DividendThermometerColdThreshold = clamped;
            _settings.Save();
        }
    }

    public string ColdThresholdText => $"{_coldThreshold:0}°";

    // ---- Temperature detail popup (click an index temperature card) ----
    public bool IsTemperatureDetailOpen { get => _isTemperatureDetailOpen; private set => SetProperty(ref _isTemperatureDetailOpen, value); }
    public DividendTemperatureDetailUi? TemperatureDetail { get => _temperatureDetail; private set => SetProperty(ref _temperatureDetail, value); }

    /// <summary>Manual refresh (top-bar “刷新行情”): daily histories, valuation inputs, real-time quotes and minute bars.</summary>
    public override Task RefreshAsync() => _session.RefreshAllAsync(includeIntraday: true);

    /// <summary>
    /// 60-second auto refresh: real-time quotes plus the minute bars behind the
    /// intraday cards. Polling stops once every market has closed (plus a short
    /// settle window), so the cards stay frozen on the 15:00 A-share close (16:00
    /// for the Hang Seng index) instead of following the sources' post-close stamps.
    /// </summary>
    public Task AutoRefreshAsync()
    {
        var now = BeijingClock.Now;
        if (!DividendIndexCatalog.All.Any(info => DividendAnalytics.IsQuoteRefreshDue(info, now)))
            return Task.CompletedTask;
        return _session.RefreshRealtimeAsync(includeIntraday: true);
    }

    /// <summary>3-hour background refresh of the daily history series and valuation inputs.</summary>
    public Task RefreshHistoryAsync() => _session.RefreshHistoryAsync();

    /// <summary>Load the six series and valuation inputs the first time the dividend page is opened.</summary>
    public Task EnsureLoadedAsync()
    {
        if (_session.HasLoadedOnce && !_session.IsBusy) return _session.EnsureIntradayFreshAsync();
        return _session.IsBusy ? Task.CompletedTask : _session.RefreshAllAsync(includeIntraday: true);
    }

    private void SyncDetailRangeOptions()
    {
        foreach (var option in DetailRangeOptions) option.IsSelected = option.Key == _detailRangeKey;
    }

    private void SyncTemperatureDetailRangeOptions()
    {
        foreach (var option in TemperatureDetailRangeOptions) option.IsSelected = option.Key == _temperatureDetailRangeKey;
    }

    private void SyncValuationDetailRangeOptions()
    {
        foreach (var option in ValuationDetailRangeOptions) option.IsSelected = option.Key == _valuationDetailRangeKey;
    }

    private void OnSessionChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        Notice = _session.Notice;
        RebuildCards();
        RebuildValuation();
        if (IsDetailOpen) RebuildDetailCard();
        if (IsValuationDetailOpen) RebuildValuationDetail();
        if (IsTemperatureDetailOpen) RebuildTemperatureDetail();
    }

    private void RebuildDetailCard()
    {
        if (_detailIndexId is null)
        {
            DetailCard = null;
            return;
        }
        var info = DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _detailIndexId);
        DetailCard = info is null ? null : BuildDetailCard(info, _detailRangeKey);
        Raise(nameof(DetailRangeLabel));
    }

    // =====================================================================================
    // Block 1 + detail: intraday snapshots and daily ranges
    // =====================================================================================

    private sealed class IntradaySnapshot
    {
        public bool HasChart;
        public List<ChartPoint> Points = [];
        public double PrevClose;
        public double LastValue;
        public DateTime LastTime;
        public double? LastPct;
        public bool LiveIntraday;
        public bool SameDay;
        public double? High;
        public double? Low;
        public int Count;
        public string Message = "";
        public double? FallbackValue;
        public double? FallbackPct;
        public bool FallbackSession;
    }

    private IntradaySnapshot SnapshotIntraday(
        DividendIndexInfo info, DividendQuote? quote, bool live, bool closed, DateTime stamp, string quoteTag, DateTime now)
    {
        var intraday = _session.GetIntraday(info.Id);
        if (intraday is { Points.Count: >= 1 })
        {
            var prevClose = intraday.PrevClose;
            var points = new List<ChartPoint>(intraday.Points.Count + 1);
            foreach (var point in intraday.Points)
            {
                double? pct = prevClose > 0 ? (point.Value / prevClose - 1) * 100 : null;
                points.Add(new ChartPoint(point.Time, point.Value, point.Value, pct, pct));
            }
            var lastTime = intraday.Points[^1].Time;
            var lastValue = intraday.Points[^1].Value;
            double? lastPct = prevClose > 0 ? (lastValue / prevClose - 1) * 100 : null;
            // The quote can be a few seconds ahead of the last 1-minute bar; overlay it
            // during the session only — after the close the 15:00 minute bar is the close.
            if (live && quote is not null && quote.QuoteDate == lastTime.Date && quote.QuoteTime > lastTime)
            {
                lastTime = quote.QuoteTime;
                lastValue = quote.Current;
                lastPct = quote.ChangePct;
                points.Add(new ChartPoint(lastTime, lastValue, lastValue, lastPct, lastPct));
            }
            return new IntradaySnapshot
            {
                HasChart = true,
                Points = points,
                PrevClose = prevClose,
                LastValue = lastValue,
                LastTime = lastTime,
                LastPct = lastPct,
                LiveIntraday = live && quote is not null && quote.QuoteDate == lastTime.Date,
                SameDay = lastTime.Date == now.Date,
                High = points.Max(p => p.Value),
                Low = points.Min(p => p.Value),
                Count = points.Count,
            };
        }

        // No minute data yet (or the index has no intraday source, e.g. SPCLLHCP).
        var snapshot = new IntradaySnapshot();
        if ((live || closed) && quote is not null)
        {
            snapshot.FallbackValue = quote.Current;
            snapshot.FallbackPct = quote.ChangePct;
            snapshot.FallbackSession = true;
        }
        else if (_session.GetSeries(info.Id) is { Points.Count: >= 2 } series)
        {
            var daily = DividendAnalytics.BuildDailySeries(series.Points);
            snapshot.FallbackValue = daily[^1].Close;
            snapshot.FallbackPct = daily[^1].DailyPct;
        }
        snapshot.Message = _session.IsBusy || !_session.HasLoadedOnce
            ? "正在载入分时走势…"
            : info.QuoteProvider == DividendQuoteProvider.CnbcQuote
                ? "该指数暂无分时走势"
                : "分时走势暂无数据";
        return snapshot;
    }

    private void RebuildCards()
    {
        var now = BeijingClock.Now;
        var cards = new List<DividendIndexCardUi>(DividendIndexCatalog.All.Count);
        var withData = 0;
        var cacheCount = 0;
        DateTime? latestDate = null;
        DateTime? latestFetched = _session.QuotesFetchedAt == default ? null : _session.QuotesFetchedAt;
        if (_session.IntradayFetchedAt != default && (latestFetched is null || _session.IntradayFetchedAt > latestFetched))
            latestFetched = _session.IntradayFetchedAt;
        DateTime? liveQuoteTime = null;

        foreach (var info in DividendIndexCatalog.All)
        {
            var series = _session.GetSeries(info.Id);
            var quote = _session.GetQuote(info.Id);
            var close = info.CloseTime;
            var live = DividendAnalytics.IsLiveQuote(quote, now, close);
            var closed = DividendAnalytics.IsCloseQuote(quote, now, close);
            var stamp = quote is null ? default : DividendAnalytics.QuoteStamp(quote, close);
            var quoteTag = live ? "实时" : "收盘";
            if (series is not null && series.FetchedAt != default && (latestFetched is null || series.FetchedAt > latestFetched))
                latestFetched = series.FetchedAt;

            var snapshot = SnapshotIntraday(info, quote, live, closed, stamp, quoteTag, now);
            if (snapshot.HasChart)
            {
                var day = snapshot.LastTime.Date;
                var freshToday = snapshot.SameDay;
                withData++;
                if (series?.IsFromCache == true && !freshToday) cacheCount++;
                if (latestDate is null || day > latestDate) latestDate = day;
                if (snapshot.LiveIntraday && (liveQuoteTime is null || stamp > liveQuoteTime)) liveQuoteTime = stamp;
                var lastPct = snapshot.LastPct;
                cards.Add(new DividendIndexCardUi
                {
                    IndexId = info.Id,
                    Name = info.Name,
                    FullName = info.FullName,
                    Code = info.Code,
                    Market = info.Market,
                    SourceLabel = info.Source,
                    ChartPoints = snapshot.Points,
                    BaselineValue = snapshot.PrevClose,
                    LatestValueText = snapshot.LastValue.ToString("F2", Inv),
                    DailyText = lastPct is null ? "" : "日 " + UiFormat.SignedPct(lastPct, 2),
                    DailyBrush = UiPalette.ReturnBrush(lastPct),
                    LatestDateText = snapshot.LiveIntraday
                        ? $"实时 {stamp:HH:mm}"
                        : snapshot.SameDay ? $"分时 {snapshot.LastTime:HH:mm}" : $"分时 {snapshot.LastTime:MM-dd HH:mm}",
                    RangeReturnText = lastPct is null ? "--" : UiFormat.SignedPct(lastPct, 2),
                    RangeReturnBrush = UiPalette.ReturnBrush(lastPct),
                    Accent = lastPct is null ? UiPalette.Accent : UiPalette.ReturnBrush(lastPct),
                    RangeText = snapshot.SameDay
                        ? $"分时 · 截至 {snapshot.LastTime:HH:mm}"
                        : $"分时 · {snapshot.LastTime:MM-dd HH:mm}",
                    RangeTitle = "盘中",
                    HasData = true,
                    HasChart = true,
                    IsFromCache = series?.IsFromCache == true && !freshToday,
                    IsLive = snapshot.LiveIntraday,
                    Tooltip = $"{info.FullName}（{info.Code}）\n{info.Market} · {info.Currency} · 分时来源：雪球行情（1 分钟）\n" +
                              $"昨收 {snapshot.PrevClose:F2}，最新 {snapshot.LastValue:F2}（{UiFormat.SignedPct(lastPct, 2)}）\n" +
                              "点击卡片查看日线详情（分时 / 近1月 … 近10年 / 全部）；走势仅作研究参考。",
                });
                continue;
            }

            var hasAny = snapshot.FallbackValue is not null;
            if (hasAny)
            {
                withData++;
                if (snapshot.FallbackSession && quote is not null)
                {
                    if (latestDate is null || quote.QuoteDate > latestDate) latestDate = quote.QuoteDate;
                    if (liveQuoteTime is null || stamp > liveQuoteTime) liveQuoteTime = stamp;
                }
                else if (series is not null && series.LastDate != default && (latestDate is null || series.LastDate > latestDate))
                {
                    latestDate = series.LastDate;
                }
                if (series?.IsFromCache == true && !snapshot.FallbackSession) cacheCount++;
            }
            cards.Add(new DividendIndexCardUi
            {
                IndexId = info.Id,
                Name = info.Name,
                FullName = info.FullName,
                Code = info.Code,
                Market = info.Market,
                SourceLabel = info.Source,
                ChartPoints = [],
                BaselineValue = double.NaN,
                LatestValueText = snapshot.FallbackValue is null ? "--" : snapshot.FallbackValue.Value.ToString("F2", Inv),
                DailyText = snapshot.FallbackPct is null ? "" : "日 " + UiFormat.SignedPct(snapshot.FallbackPct.Value, 2),
                DailyBrush = UiPalette.ReturnBrush(snapshot.FallbackPct),
                LatestDateText = snapshot.FallbackSession && quote is not null
                    ? $"{quoteTag} {stamp:HH:mm}"
                    : series?.LastDate is { } lastDate && lastDate != default ? $"截至 {lastDate:yyyy-MM-dd}" : "",
                RangeReturnText = snapshot.FallbackPct is null ? "--" : UiFormat.SignedPct(snapshot.FallbackPct.Value, 2),
                RangeReturnBrush = UiPalette.ReturnBrush(snapshot.FallbackPct),
                Accent = snapshot.FallbackPct is null ? UiPalette.Accent : UiPalette.ReturnBrush(snapshot.FallbackPct),
                RangeText = "",
                RangeTitle = "盘中",
                HasData = hasAny,
                HasChart = false,
                ChartMessage = snapshot.Message,
                IsFromCache = series?.IsFromCache == true && !snapshot.FallbackSession,
                IsLive = snapshot.FallbackSession && live,
                Tooltip = $"{info.FullName}（{info.Code}）\n{info.Market} · {info.Currency} · {info.Source}\n" +
                          "该指数暂无分时走势，卡片展示最新点位与当日涨跌；点击卡片查看日线详情（近1月 … 近10年 / 全部）。",
            });
        }
        Cards = cards;

        if (_session.IsBusy && withData < DividendIndexCatalog.All.Count)
            BadgeText = withData > 0 ? $"载入中 {withData}/6" : "载入中";
        else if (withData == 0)
            BadgeText = "暂无数据";
        else if (cacheCount > 0)
            BadgeText = "缓存快照";
        else
            BadgeText = "实时快照";

        SnapshotLine = liveQuoteTime is not null
            ? $"数据源快照  {liveQuoteTime:yyyy-MM-dd HH:mm}"
            : latestDate is not null
                ? $"数据源快照  {latestDate:yyyy-MM-dd} 收盘"
                : "数据源快照  --";
        FetchedLine = latestFetched is null ? "本机快照  --" : $"本机快照  {UiFormat.DateTimeText(latestFetched)}";
    }

    /// <summary>Build the popup content for one index and the selected detail range.</summary>
    private DividendIndexCardUi BuildDetailCard(DividendIndexInfo info, string rangeKey)
    {
        var now = BeijingClock.Now;
        var series = _session.GetSeries(info.Id);
        var quote = _session.GetQuote(info.Id);
        var close = info.CloseTime;
        var live = DividendAnalytics.IsLiveQuote(quote, now, close);
        var closed = DividendAnalytics.IsCloseQuote(quote, now, close);
        var stamp = quote is null ? default : DividendAnalytics.QuoteStamp(quote, close);
        var quoteTag = live ? "实时" : "收盘";
        var label = DetailRangeDefs.FirstOrDefault(r => r.Key == rangeKey).Label ?? "近1年";

        if (rangeKey == DividendAnalytics.IntradayRangeKey)
            return BuildIntradayDetailCard(info, series, quote, live, closed, stamp, quoteTag, now, label);

        var effective = series is { Points.Count: >= 2 }
            ? DividendAnalytics.MergeLiveQuote(series.Points, quote, now)
            : null;
        if (effective is null || effective.Count == 0)
        {
            var hasQuote = quote is not null && quote.Current > 0 && (live || closed || quote.QuoteDate == now.Date);
            return new DividendIndexCardUi
            {
                IndexId = info.Id,
                Name = info.Name,
                FullName = info.FullName,
                Code = info.Code,
                Market = info.Market,
                SourceLabel = info.Source,
                ChartPoints = [],
                LatestValueText = hasQuote ? quote!.Current.ToString("F2", Inv) : "--",
                DailyText = hasQuote ? "日 " + UiFormat.SignedPct(quote!.ChangePct, 2) : "",
                DailyBrush = UiPalette.ReturnBrush(hasQuote ? quote!.ChangePct : null),
                LatestDateText = hasQuote ? $"{quoteTag} {stamp:HH:mm}" : "",
                RangeReturnText = "--",
                RangeReturnBrush = UiPalette.Muted,
                Accent = UiPalette.Flat,
                RangeText = label,
                RangeTitle = "区间",
                HasData = hasQuote,
                HasChart = false,
                ChartMessage = _session.IsBusy ? "正在载入指数走势…" : "暂无历史走势",
                SpanNote = "日线历史暂未载入，请稍后重试或点击右上角“刷新行情”。",
                Tooltip = $"{info.FullName}（{info.Code}）",
            };
        }

        var summary = DividendAnalytics.Summarize(effective, rangeKey);
        var bars = summary.Bars;
        if (bars.Count == 0)
        {
            return new DividendIndexCardUi
            {
                IndexId = info.Id,
                Name = info.Name,
                FullName = info.FullName,
                Code = info.Code,
                Market = info.Market,
                SourceLabel = info.Source,
                ChartPoints = [],
                LatestValueText = "--",
                DailyText = "",
                DailyBrush = UiPalette.Muted,
                LatestDateText = "",
                RangeReturnText = "--",
                RangeReturnBrush = UiPalette.Muted,
                Accent = UiPalette.Flat,
                RangeText = label,
                RangeTitle = "区间",
                HasData = false,
                HasChart = false,
                ChartMessage = _session.IsBusy ? "正在载入指数走势…" : "暂无历史走势",
                Tooltip = $"{info.FullName}（{info.Code}）",
            };
        }

        var last = bars[^1];
        var isLive = live && quote is not null && quote.QuoteDate >= last.Date.Date;
        var isClosed = closed && quote is not null && quote.QuoteDate >= last.Date.Date;
        var hasSessionQuote = isLive || isClosed;
        var periodReturn = summary.PeriodReturnPct;
        var annualized = DividendAnalytics.AnnualizedReturnPct(bars[0].Date, bars[0].Close, last.Date, last.Close);
        var spanDays = (last.Date - bars[0].Date).TotalDays;
        // Annualised return is only shown for windows of one year or more: the 分时 / 近1月 /
        // 近3月 / 近6月 ranges (and any window whose available data spans less than a year)
        // hide the 年化收益 card entirely.
        var showAnnualized = rangeKey is "1y" or "3y" or "5y" or "10y" or "all"
                             && spanDays >= 360 && annualized is not null;
        var annualizedSubText = showAnnualized
            ? $"按 {spanDays:F0} 个自然日折算"
            : "";
        var annualizedText = showAnnualized ? UiFormat.SignedPct(annualized!.Value, 2) : "--";
        var annualizedNote = showAnnualized
            ? $"，年化收益 {annualizedText}（{spanDays:F0} 个自然日）"
            : "";
        var quoteNote = hasSessionQuote
            ? $"\n{quoteTag}：{quote!.Current:F2}（{stamp:HH:mm}，较昨收 {UiFormat.SignedPct(quote.ChangePct, 2)}）· 来源：{quote.Source}"
            : "";

        // Explain when the source cannot cover the whole requested window (CNBC
        // serves about three years of daily bars for SPCLLHCP / HSSCSOY).
        var firstDate = series!.FirstDate.Date;
        var requestedStart = DividendAnalytics.StartDateFor(last.Date, rangeKey);
        string spanNote;
        if (rangeKey == "all")
        {
            spanNote = info.Provider == DividendIndexProvider.Cnbc
                ? $"全部可得日线：{firstDate:yyyy-MM-dd} 至 {last.Date:yyyy-MM-dd}，共 {bars.Count:N0} 个交易日（数据源仅提供约 3 年日线）"
                : $"全部可得日线：{firstDate:yyyy-MM-dd} 至 {last.Date:yyyy-MM-dd}，共 {bars.Count:N0} 个交易日";
        }
        else if (requestedStart is not null && firstDate > requestedStart.Value.AddDays(25))
        {
            spanNote = $"数据源仅提供 {firstDate:yyyy-MM-dd} 起的日线，{label}按全部可得数据展示（{bars.Count:N0} 个交易日）";
        }
        else
        {
            spanNote = $"数据区间 {bars[0].Date:yyyy-MM-dd} 至 {bars[^1].Date:yyyy-MM-dd}，共 {bars.Count:N0} 个交易日";
        }

        return new DividendIndexCardUi
        {
            IndexId = info.Id,
            Name = info.Name,
            FullName = info.FullName,
            Code = info.Code,
            Market = info.Market,
            SourceLabel = info.Source,
            ChartPoints = bars
                .Select(b => new ChartPoint(b.Date, b.Close, b.Close, b.DailyPct, b.CumulativePct))
                .ToList(),
            BaselineValue = double.NaN,
            LatestValueText = last.Close.ToString("F2", Inv),
            DailyText = summary.LatestDailyPct is null ? "" : "日 " + UiFormat.SignedPct(summary.LatestDailyPct, 2),
            DailyBrush = UiPalette.ReturnBrush(summary.LatestDailyPct),
            LatestDateText = isLive
                ? $"实时 {stamp:HH:mm}"
                : isClosed ? $"收盘 {stamp:HH:mm}" : $"截至 {last.Date:yyyy-MM-dd}",
            RangeReturnText = periodReturn is null ? "--" : UiFormat.SignedPct(periodReturn, 2),
            RangeReturnBrush = UiPalette.ReturnBrush(periodReturn),
            Accent = periodReturn is null ? UiPalette.Accent : UiPalette.ReturnBrush(periodReturn),
            RangeText = $"{label} · {bars.Count:N0} 个交易日",
            RangeTitle = "区间",
            HasData = true,
            HasChart = true,
            IsFromCache = series.IsFromCache && !hasSessionQuote,
            IsLive = isLive,
            PeriodHighText = summary.PeriodHigh is null ? "--" : summary.PeriodHigh.Value.ToString("F2", Inv),
            PeriodLowText = summary.PeriodLow is null ? "--" : summary.PeriodLow.Value.ToString("F2", Inv),
            UpDaysText = summary.UpDays.ToString("N0", Inv),
            DownDaysText = summary.DownDays.ToString("N0", Inv),
            TradingDaysText = bars.Count.ToString("N0", Inv),
            SpanNote = spanNote,
            DailyTitle = "最新一日涨跌",
            AnnualizedReturnText = annualizedText,
            AnnualizedReturnBrush = showAnnualized ? UiPalette.ReturnBrush(annualized) : UiPalette.Muted,
            AnnualizedSubText = annualizedSubText,
            ShowAnnualized = showAnnualized,
            Tooltip = $"{info.FullName}（{info.Code}）\n{info.Market} · {info.Currency} · {info.Source}{quoteNote}\n" +
                      $"{label}：{bars.Count:N0} 个交易日，区间涨跌 {UiFormat.SignedPct(periodReturn, 2)}{annualizedNote}（{bars[0].Date:yyyy-MM-dd} → {last.Date:yyyy-MM-dd}），最新点位 {last.Close:F2}（{last.Date:yyyy-MM-dd}）\n" +
                      "价格指数，不含股息；走势仅作研究参考。",
        };
    }

    private DividendIndexCardUi BuildIntradayDetailCard(
        DividendIndexInfo info,
        DividendIndexSeries? series,
        DividendQuote? quote,
        bool live,
        bool closed,
        DateTime stamp,
        string quoteTag,
        DateTime now,
        string label)
    {
        var snapshot = SnapshotIntraday(info, quote, live, closed, stamp, quoteTag, now);
        if (!snapshot.HasChart)
        {
            var hasQuote = snapshot.FallbackValue is not null;
            return new DividendIndexCardUi
            {
                IndexId = info.Id,
                Name = info.Name,
                FullName = info.FullName,
                Code = info.Code,
                Market = info.Market,
                SourceLabel = info.Source,
                ChartPoints = [],
                LatestValueText = snapshot.FallbackValue is null ? "--" : snapshot.FallbackValue.Value.ToString("F2", Inv),
                DailyText = snapshot.FallbackPct is null ? "" : "日 " + UiFormat.SignedPct(snapshot.FallbackPct.Value, 2),
                DailyBrush = UiPalette.ReturnBrush(snapshot.FallbackPct),
                LatestDateText = snapshot.FallbackSession && quote is not null
                    ? $"{quoteTag} {stamp:HH:mm}"
                    : series?.LastDate is { } ld && ld != default ? $"截至 {ld:yyyy-MM-dd}" : "",
                RangeReturnText = snapshot.FallbackPct is null ? "--" : UiFormat.SignedPct(snapshot.FallbackPct.Value, 2),
                RangeReturnBrush = UiPalette.ReturnBrush(snapshot.FallbackPct),
                Accent = UiPalette.Flat,
                RangeText = label,
                RangeTitle = "盘中",
                HasData = hasQuote,
                HasChart = false,
                ChartMessage = snapshot.Message,
                SpanNote = info.QuoteProvider == DividendQuoteProvider.CnbcQuote
                    ? "该指数的行情源（CNBC）不提供盘中分时，可切换近1月 / 近1年 / 近3年查看日线走势。"
                    : "分时数据暂未取到，请稍后重试。",
                Tooltip = $"{info.FullName}（{info.Code}）",
            };
        }

        var sameDay = snapshot.SameDay;
        return new DividendIndexCardUi
        {
            IndexId = info.Id,
            Name = info.Name,
            FullName = info.FullName,
            Code = info.Code,
            Market = info.Market,
            SourceLabel = info.Source,
            ChartPoints = snapshot.Points,
            BaselineValue = snapshot.PrevClose,
            LatestValueText = snapshot.LastValue.ToString("F2", Inv),
            DailyText = snapshot.LastPct is null ? "" : "日 " + UiFormat.SignedPct(snapshot.LastPct, 2),
            DailyBrush = UiPalette.ReturnBrush(snapshot.LastPct),
            LatestDateText = snapshot.LiveIntraday
                ? $"实时 {stamp:HH:mm}"
                : sameDay ? $"分时 {snapshot.LastTime:HH:mm}" : $"分时 {snapshot.LastTime:MM-dd HH:mm}",
            RangeReturnText = snapshot.LastPct is null ? "--" : UiFormat.SignedPct(snapshot.LastPct, 2),
            RangeReturnBrush = UiPalette.ReturnBrush(snapshot.LastPct),
            Accent = snapshot.LastPct is null ? UiPalette.Accent : UiPalette.ReturnBrush(snapshot.LastPct),
            RangeText = sameDay ? $"分时 · 截至 {snapshot.LastTime:HH:mm}" : $"分时 · {snapshot.LastTime:MM-dd HH:mm}",
            RangeTitle = "盘中",
            HasData = true,
            HasChart = true,
            IsFromCache = series?.IsFromCache == true && !sameDay,
            IsLive = snapshot.LiveIntraday,
            PeriodHighText = snapshot.High is null ? "--" : snapshot.High.Value.ToString("F2", Inv),
            PeriodLowText = snapshot.Low is null ? "--" : snapshot.Low.Value.ToString("F2", Inv),
            UpDaysText = "--",
            DownDaysText = "--",
            TradingDaysText = snapshot.Count.ToString("N0", Inv) + " 点",
            SpanNote = $"分时区间 09:30–{snapshot.LastTime:HH:mm}，共 {snapshot.Count} 个分钟点；虚线为昨收 {snapshot.PrevClose:F2}",
            DailyTitle = "当日涨跌",
            AnnualizedSubText = "",
            ShowAnnualized = false,
            Tooltip = $"{info.FullName}（{info.Code}）\n{info.Market} · {info.Currency} · 分时来源：雪球行情（1 分钟）\n" +
                      $"昨收 {snapshot.PrevClose:F2}，最新 {snapshot.LastValue:F2}（{UiFormat.SignedPct(snapshot.LastPct, 2)}）\n" +
                      "价格为价格指数，不含股息；走势仅作研究参考。",
        };
    }

    // =====================================================================================
    // Block 2 + 3: valuation table and dividend thermometer
    // =====================================================================================

    private static readonly Brush ZoneIce = UiPalette.Freeze("#3D7EA6");
    private static readonly Brush ZoneCold = UiPalette.Freeze("#2F948A");
    private static readonly Brush ZoneNeutral = UiPalette.Freeze("#A9852F");
    private static readonly Brush ZoneWarm = UiPalette.Freeze("#D2783C");
    private static readonly Brush ZoneHot = UiPalette.Freeze("#C94D38");

    private static readonly Brush HeatIceBg = UiPalette.Freeze("#E8F1F8");
    private static readonly Brush HeatColdBg = UiPalette.Freeze("#E8F4F2");
    private static readonly Brush HeatNeutralBg = UiPalette.Freeze("#F8F5EA");
    private static readonly Brush HeatWarmBg = UiPalette.Freeze("#FBEFE3");
    private static readonly Brush HeatHotBg = UiPalette.Freeze("#F9E7E1");

    private static Brush ZoneBrush(string zoneKey) => zoneKey switch
    {
        "ice" => ZoneIce,
        "cold" => ZoneCold,
        "neutral" => ZoneNeutral,
        "warm" => ZoneWarm,
        "hot" => ZoneHot,
        _ => UiPalette.Flat,
    };

    private static Brush HeatBackground(double? heat)
    {
        if (heat is null) return Brushes.Transparent;
        var h = Math.Clamp(heat.Value, 0, 100);
        if (h < 20) return HeatIceBg;
        if (h < 40) return HeatColdBg;
        if (h < 60) return HeatNeutralBg;
        if (h < 80) return HeatWarmBg;
        return HeatHotBg;
    }

    private void RebuildValuation()
    {
        var yields = _session.GetTenYearYields();
        var metrics = new List<DividendValuationMetrics>(DividendIndexCatalog.All.Count);
        var rows = new List<DividendValuationRowUi>(DividendIndexCatalog.All.Count);
        DateTime? latestValDate = null;
        DateTime? latestFetch = null;
        foreach (var info in DividendIndexCatalog.All)
        {
            var raw = _session.GetValuation(info.Id);
            var series = _session.GetSeries(info.Id);
            var m = DividendValuationAnalytics.Evaluate(info, raw, series?.Points ?? [], yields);
            metrics.Add(m);
            rows.Add(BuildValuationRow(info, m));
            if (m.ValuationDate is { } vd && (latestValDate is null || vd > latestValDate)) latestValDate = vd;
            if (raw is not null && raw.FetchedAt != default && (latestFetch is null || raw.FetchedAt > latestFetch))
                latestFetch = raw.FetchedAt;
        }
        ValuationRows = rows;
        HasValuation = metrics.Any(m => m.PeStats.HasValue || m.PbStats.HasValue
                                        || m.DividendYieldStats.HasValue || m.RoeStats.HasValue);
        ValuationDateText = latestValDate is not null
            ? $"估值数据截至 {latestValDate:yyyy-MM-dd}"
            : IsBusy ? "估值数据载入中…" : "暂无估值数据";
        ValuationFetchText = latestFetch is not null ? $"估值更新  {UiFormat.DateTimeText(latestFetch)}" : "估值更新  --";
        ValuationSourceText =
            "股息率 / PB / PE / ROE：易方达指数直通车（H30269、931446、930955、932422、HSSCSOY）；" +
            "SPCLLHCP：数息路（平安指数口径）。分位与中位按近 10 年窗口（历史不足按全部可得数据）计算；" +
            "点击任意一行查看各指标百分位与历史曲线。缺失项以 “—” 显示。";

        var summary = DividendValuationAnalytics.Summarize(metrics);
        TemperatureScore = summary.Score ?? double.NaN;
        TemperatureZoneLabel = summary.ZoneLabel;
        TemperatureZoneBrush = ZoneBrush(summary.ZoneKey);
        TemperatureScoreText = summary.Score is null ? "--" : summary.Score.Value.ToString("F1", Inv) + "°";
        TemperatureVerdictText = summary.Score is null
            ? (IsBusy ? "正在读取红利估值数据…" : "估值数据不足，暂无法给出红利温度。")
            : $"综合 {summary.IncludedCount}/{summary.TotalCount} 只指数，红利低波整体处于「{summary.ZoneLabel}」区间。";

        var comps = summary.Components.Count > 0
            ? summary.Components
            : DividendValuationAnalytics.ComponentCatalog
                .Select(c => new DividendCompositeComponent(c.Key, c.Name, c.Weight, 0, null, null))
                .ToList();
        TemperatureComponents = comps.Select(c => new DividendTemperatureComponentUi
        {
            Name = c.Name,
            WeightText = c.EffectiveWeight > 0
                ? $"{c.BaseWeight:F0}% → 有效 {c.EffectiveWeight:F1}%"
                : $"{c.BaseWeight:F0}%",
            ScoreText = c.Score is null ? "--" : c.Score.Value.ToString("F0", Inv) + "°",
            ContributionText = c.Contribution is null ? "--" : $"+{c.Contribution.Value.ToString("F1", Inv)}°",
            BarBrush = c.Score is null ? UiPalette.Flat : ZoneBrush(DividendValuationAnalytics.ZoneKeyFor(c.Score)),
            BarWidth = c.EffectiveWeight <= 0 ? 4 : Math.Max(6, Math.Min(150, c.EffectiveWeight / 25.0 * 150)),
            Available = c.Score is not null,
        }).ToList();

        TemperatureIndexes = summary.Indexes.Select(r =>
        {
            var info = DividendIndexCatalog.Get(r.IndexId);
            var points = new List<ChartPoint>(r.History.Count);
            foreach (var point in r.History)
            {
                points.Add(new ChartPoint(point.Date, point.Value, point.Value,
                    TooltipLabel: info.Name + " 温度",
                    TooltipValue: point.Value.ToString("F1", Inv) + "°"));
            }
            return new DividendTemperatureIndexUi
            {
                IndexId = info.Id,
                Name = info.Name,
                TempText = r.Temperature is null ? "--" : r.Temperature.Value.ToString("F1", Inv) + "°",
                ZoneLabel = r.ZoneLabel,
                Brush = ZoneBrush(r.ZoneKey),
                HasValue = r.Temperature is not null,
                Note = r.Temperature is null
                    ? (r.AvailableWeight > 0 ? $"权重 {r.AvailableWeight:F0}% · 未纳入" : "无估值 · 未纳入")
                    : $"权重 {r.AvailableWeight:F0}%",
                Points = points,
                HistoryText = points.Count > 0
                    ? $"历史温度 {points[0].Date:yyyy-MM-dd} 起 · {points.Count:N0} 个交易日"
                    : "暂无历史温度",
                ChartMessage = "暂无历史温度",
            };
        }).ToList();
        _temperatureById = summary.Indexes.ToDictionary(r => r.IndexId);

        TemperatureNote =
            "温度 0° 为极冷（极度低估）、100° 为过热（极度高估）；七项指标先换算为 0–100 的热度分，再按权重合成单只指数温度，最后按各指数权重（本版六只均为 100%）加权平均得到综合温度。" +
            "ROE 取历史分位反向计分（100 − 分位）：ROE 处于历史高位代表盈利质量强、安全边际更足，温度更低。" +
            "六只指数均已有 PE、PB、股息率、股债利差与年线偏离率；SPCLLHCP、HSSCSOY 暂无公开 ROE，计算时直接去掉 ROE 这一项，指数权重仍按 100% 计，其余四只按七项完整指标计算。" +
            "各指数历史温度曲线为逐日回溯：每个交易日只使用当日及之前可获得的数据，按滚动近 10 年窗口计算各指标分位 / 中位后合成（ROE 按最近一期报告期值延续），可用权重不足 40 的日期不给出温度；曲线末点即当前温度。";
    }

    private void RebuildTemperatureDetail()
    {
        if (_temperatureDetailIndexId is null)
        {
            TemperatureDetail = null;
            return;
        }
        var info = DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _temperatureDetailIndexId);
        if (info is null)
        {
            TemperatureDetail = null;
            return;
        }
        _temperatureById.TryGetValue(info.Id, out var row);
        var history = row?.History ?? [];
        var years = _temperatureDetailRangeKey switch { "5y" => 5, "10y" => 10, _ => 0 };
        var cutoff = years > 0 && history.Count > 0 ? history[^1].Date.AddYears(-years) : DateTime.MinValue;
        var selected = years > 0 ? history.Where(p => p.Date >= cutoff).ToList() : history.ToList();
        if (selected.Count == 0 && history.Count > 0) selected = history.ToList();
        var points = new List<ChartPoint>(selected.Count);
        foreach (var point in selected)
        {
            points.Add(new ChartPoint(point.Date, point.Value, point.Value,
                TooltipLabel: info.Name + " 温度",
                TooltipValue: point.Value.ToString("F1", Inv) + "°"));
        }

        string rangeText = "";
        string statsText = "";
        if (selected.Count > 0)
        {
            var highest = selected.MaxBy(p => p.Value)!;
            var lowest = selected.MinBy(p => p.Value)!;
            var average = selected.Average(p => p.Value);
            rangeText = $"{selected[0].Date:yyyy-MM} 至 {selected[^1].Date:yyyy-MM}  ·  {selected.Count:N0} 个交易日";
            statsText = $"区间最高 {highest.Value:F1}°（{highest.Date:yyyy-MM-dd}）  ·  最低 {lowest.Value:F1}°（{lowest.Date:yyyy-MM-dd}）  ·  均值 {average:F1}°";
        }

        var current = row?.Temperature;
        var verdict = current is null
            ? "暂无历史温度数据"
            : $"当前 {current.Value.ToString("F1", Inv)}° · {row!.ZoneLabel} · 权重 {row.AvailableWeight:F0}%";
        TemperatureDetail = new DividendTemperatureDetailUi
        {
            IndexId = info.Id,
            Name = info.Name,
            FullName = info.FullName,
            CodeAndMarket = $"{info.Code} · {info.Market}",
            TempText = current is null ? "--" : current.Value.ToString("F1", Inv) + "°",
            ZoneLabel = row?.ZoneLabel ?? "数据不足",
            ZoneBrush = ZoneBrush(row?.ZoneKey ?? DividendValuationAnalytics.ZoneUnavailable),
            VerdictText = verdict,
            Points = points,
            ChartMessage = "暂无历史温度",
            RangeText = rangeText,
            StatsText = statsText,
            Footnote = "历史温度逐日回溯：每个交易日只使用当日及之前可获得的数据，按滚动近 10 年窗口计算各指标分位 / 中位后合成单指数温度（ROE 按最近一期报告期值延续），可用权重不足 40 的日期不给出温度；曲线末点即当前温度。" +
                       "SPCLLHCP、HSSCSOY 无 ROE，计算时去掉 ROE 一项，指数权重仍按 100% 计；综合温度由六只指数温度加权平均得到。" +
                       "观察区间只切换历史温度的展示范围；曲线位于寒冷刻度线以下的部分以蓝色显示。",
        };
    }

    private void RebuildValuationDetail()
    {        if (_valuationDetailIndexId is null)
        {
            ValuationDetail = null;
            return;
        }
        var info = DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _valuationDetailIndexId);
        if (info is null)
        {
            ValuationDetail = null;
            return;
        }
        var raw = _session.GetValuation(info.Id);
        var series = _session.GetSeries(info.Id);
        var yields = _session.GetTenYearYields();
        var m = DividendValuationAnalytics.Evaluate(info, raw, series?.Points ?? [], yields);
        ValuationDetail = BuildValuationDetail(info, m, _valuationDetailRangeKey);
    }

    private static string ValuationSourceName(DividendIndexInfo info) =>
        !string.IsNullOrWhiteSpace(info.XushiluCode) ? "数息路（平安指数口径）" : "易方达指数直通车";

    private static string PercentileLabel(DividendIndicatorStats s) =>
        s.Percentile is null ? "样本不足" : $"{s.PeriodLabel}分位 {s.Percentile.Value:F0}%";

    private static DividendValuationDetailUi BuildValuationDetail(DividendIndexInfo info, DividendValuationMetrics m, string rangeKey)
    {
        var src = ValuationSourceName(info);
        var range = ValuationDetailRangeDefs.FirstOrDefault(r => r.Key == rangeKey);
        var rangeYears = range.Years;
        var rangeLabel = range.Label ?? "全部";
        static string F2(double v) => v.ToString("F2", Inv);
        static string Pct(double v) => v.ToString("F2", Inv) + "%";
        static string Signed(double v) => UiFormat.SignedPct(v, 2);

        var pe = m.PeStats;
        var pb = m.PbStats;
        var dy = m.DividendYieldStats;
        var roe = m.RoeStats;
        var spread = m.SpreadStats;
        var ma = m.MaDeviationStats;

        var indicators = new List<DividendValuationIndicatorUi>(6)
        {
            BuildIndicator("dividend_yield", "股息率", "越高越冷", dy, Pct,
                dy.Percentile is null ? null : 100 - dy.Percentile,
                "股息率 = 近 12 个月现金分红 / 指数点位；分位越高代表股息率处于历史高位、估值越冷，热度分 = 100 − 分位。",
                "交易日", src, rangeYears),
            BuildIndicator("pe", "市盈率 PE", "越高越热", pe, F2, pe.Percentile,
                "市盈率 PE(TTM)；分位越高代表估值越贵。温度计中 PE 另按相对近 10 年中位数的偏离计分（±30% 对应 0–100），与「估值位置」共同刻画 PE。",
                "交易日", src, rangeYears),
            BuildIndicator("pb", "市净率 PB", "越高越热", pb, F2, pb.Percentile,
                "市净率 = 指数总市值 / 归母净资产（LF）；分位越高代表估值越贵，热度分 = 分位。",
                "交易日", src, rangeYears),
            BuildIndicator("roe", "净资产收益率 ROE", "越高越冷", roe, Pct,
                roe.Percentile is null ? null : 100 - roe.Percentile,
                roe.HasValue
                    ? "ROE = 近四个报告期归母净利润 / 归母净资产（季度值）；分位越高代表盈利质量越强、安全边际越足，热度分 = 100 − 分位。"
                    : "公开数据源暂未提供该指数的 ROE：易方达指数直通车覆盖四只中证系指数，数息路不提供 ROE。",
                "报告期", src, rangeYears),
            BuildIndicator("spread", "股债利差", "越高越冷", spread, Pct,
                spread.Percentile is null ? null : 100 - spread.Percentile,
                m.TenYearYieldPct is { } ty && spread.Value is { } sv
                    ? $"股债利差 = 盈利收益率（100 / PE = {(sv + ty).ToString("F2", Inv)}%）− 10 年期国债收益率（{ty.ToString("F2", Inv)}%，{m.TenYearYieldDate:yyyy-MM-dd}）；分位越低代表股票相对债券越贵，热度分 = 100 − 分位。"
                    : "股债利差 = 盈利收益率（100 / PE）− 10 年期国债收益率。",
                "交易日", "PE 源 + 10 年期国债", rangeYears),
            BuildIndicator("ma_deviation", "年线偏离率", "越高越热", ma, Signed, ma.Percentile,
                m.Ma250 is { } ma250 && ma.HasValue
                    ? $"年线偏离率 = 最新点位 / 250 日移动平均线（{ma250.ToString("F2", Inv)}）− 1；热度分按 ±20% 偏离线性折算（0–100），分位越高代表越偏离年线上方。"
                    : "年线偏离率 = 最新点位 / 250 日移动平均线 − 1。",
                "交易日", "指数日线", rangeYears),
        };

        var verdict = m.Temperature is null
            ? "可用指标权重不足 40，暂不给出温度"
            : $"可用权重 {m.AvailableWeight:F0}/100 · 温度 {m.Temperature.Value.ToString("F1", Inv)}° · {m.ZoneLabel}";
        var curveNote = rangeYears > 0
            ? $"图表只展示{rangeLabel}（自各指标最新日期向前 {rangeYears} 年）内可得的历史曲线，切换观察区间不改变分位、中位与温度；"
            : "图表展示全部可得历史曲线；";
        return new DividendValuationDetailUi
        {
            IndexId = info.Id,
            Name = info.Name,
            FullName = info.FullName,
            CodeAndMarket = $"{info.Code} · {info.Market}",
            ValuationDateText = m.ValuationDate is { } vd ? $"估值数据截至 {vd:yyyy-MM-dd}" : "暂无估值数据",
            VerdictText = verdict,
            ZoneBrush = ZoneBrush(m.ZoneKey),
            Indicators = indicators,
            Footnote = "分位与中位按近 10 年窗口（历史不足按全部可得数据）计算；" + curveNote +
                       "估值来源：" + (m.Source.Length > 0 ? m.Source : src) + "。",
        };
    }

    private static DividendValuationIndicatorUi BuildIndicator(
        string key,
        string name,
        string directionHint,
        DividendIndicatorStats stats,
        Func<double, string> format,
        double? heatScore,
        string note,
        string sampleUnit,
        string sourceLabel,
        int rangeYears)
    {
        if (!stats.HasValue)
        {
            return new DividendValuationIndicatorUi
            {
                Key = key,
                Name = name,
                DirectionHint = directionHint,
                ValueText = "—",
                PercentileText = "暂无数据",
                MedianText = "—",
                Note = note,
                SampleText = "",
                Points = [],
                Accent = UiPalette.Flat,
                HasValue = false,
                ChartMessage = "暂无公开数据",
            };
        }
        // 观察区间只截取曲线展示范围：以该指标最新日期为锚点向前 N 年；分位 / 中位仍用完整序列。
        DateTime? cutoff = rangeYears > 0 && stats.Series.Count > 0
            ? stats.Series[^1].Date.AddYears(-rangeYears)
            : null;
        var points = new List<ChartPoint>(stats.Series.Count);
        foreach (var point in stats.Series)
        {
            if (cutoff is { } from && point.Date < from) continue;
            points.Add(new ChartPoint(point.Date, point.Value, point.Value,
                TooltipLabel: name, TooltipValue: format(point.Value)));
        }
        return new DividendValuationIndicatorUi
        {
            Key = key,
            Name = name,
            DirectionHint = directionHint,
            ValueText = format(stats.Value!.Value),
            PercentileText = stats.Percentile is null
                ? $"{stats.PeriodLabel}样本不足"
                : $"{stats.PeriodLabel}分位 {stats.Percentile.Value:F0}%",
            MedianText = stats.Median is null ? "中位 --" : $"中位 {format(stats.Median.Value)}",
            Note = note,
            SampleText = $"分位窗口 {stats.StartDate:yyyy-MM-dd} 至 {stats.Date:yyyy-MM-dd} · {stats.SampleCount:N0} 个{sampleUnit}（{sourceLabel}）",
            Points = points,
            Accent = heatScore is null ? UiPalette.Flat : ZoneBrush(DividendValuationAnalytics.ZoneKeyFor(heatScore)),
            HasValue = true,
        };
    }

    private static DividendValuationRowUi BuildValuationRow(DividendIndexInfo info, DividendValuationMetrics m) => new()
    {
        IndexId = info.Id,
        Name = info.Name,
        Code = info.Code,
        CellDividendYield = BuildDividendYieldCell(info, m),
        CellPe = BuildPeCell(info, m),
        CellPb = BuildPbCell(info, m),
        CellRoe = BuildRoeCell(info, m),
        CellSpread = BuildSpreadCell(info, m),
        CellPosition = BuildPositionCell(info, m),
        CellMaDeviation = BuildMaDeviationCell(info, m),
    };

    private static DividendValuationCellUi MissingCell(string key, string tip) => new()
    {
        MetricKey = key,
        Text = "—",
        SubText = "暂无数据",
        TextBrush = UiPalette.Subtle,
        Background = Brushes.Transparent,
        HasValue = false,
        Tip = tip,
    };

    private static double? ComponentScore(DividendValuationMetrics m, string key) =>
        m.Components.FirstOrDefault(c => c.Key == key)?.Score;

    private static string PositionWord(double percentile) => percentile switch
    {
        < 20 => "很低",
        < 40 => "偏低",
        < 60 => "适中",
        < 80 => "偏高",
        _ => "很高",
    };

    private static DividendValuationCellUi BuildDividendYieldCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "dividend_yield";
        var s = m.DividendYieldStats;
        if (s.Value is null)
            return MissingCell(key, "公开数据源暂未提供该指数的股息率（易方达指数直通车与数息路均未覆盖）。");
        var pct = s.Percentile;
        var src = ValuationSourceName(info);
        var tip = $"{info.Name} 股息率 {s.Value.Value:F2}%（来源：{src}，截至 {s.Date:yyyy-MM-dd}）。" +
                  (pct is null
                      ? ""
                      : $"\n{s.PeriodLabel}分位 {pct.Value:F0}%（{s.SampleCount:N0} 个样本，分位越高代表股息率越高、估值越冷），中位 {s.Median:F2}%。") +
                  "\n热度分 = 100 − 分位；点击查看历史曲线。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = s.Value.Value.ToString("F2", Inv) + "%",
            SubText = PercentileLabel(s),
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct is null ? null : 100 - pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildRoeCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "roe";
        var s = m.RoeStats;
        if (s.Value is null)
            return MissingCell(key, "公开数据源暂未提供该指数的 ROE：易方达指数直通车仅覆盖四只中证系指数（H30269、931446、930955、932422），数息路不提供 ROE。");
        var pct = s.Percentile;
        var tip = $"{info.Name} ROE {s.Value.Value:F2}%（季度报告期值，来源：易方达指数直通车，最新报告期 {s.Date:yyyy-MM-dd}）。" +
                  (pct is null
                      ? ""
                      : $"\n{s.PeriodLabel}分位 {pct.Value:F0}%（{s.SampleCount:N0} 个报告期，中位 {s.Median:F2}%）。") +
                  "\n热度分 = 100 − 分位：ROE 处于历史高位代表盈利质量强、安全边际更足，温度更低。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = s.Value.Value.ToString("F2", Inv) + "%",
            SubText = PercentileLabel(s),
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct is null ? null : 100 - pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildPbCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "pb";
        var s = m.PbStats;
        if (s.Value is null)
            return MissingCell(key, "公开数据源暂未提供该指数的市净率（易方达指数直通车与数息路均未覆盖）。");
        var pct = s.Percentile;
        var src = ValuationSourceName(info);
        var tip = $"{info.Name} 市净率 PB {s.Value.Value:F2}（来源：{src}，截至 {s.Date:yyyy-MM-dd}）。" +
                  (pct is null
                      ? ""
                      : $"\n{s.PeriodLabel}分位 {pct.Value:F0}%（{s.SampleCount:N0} 个交易日，分位越高代表越贵），中位 {s.Median:F2}。") +
                  "\n热度分 = 分位；点击查看历史曲线。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = s.Value.Value.ToString("F2", Inv),
            SubText = PercentileLabel(s),
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildPeCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "pe";
        var s = m.PeStats;
        if (s.Value is null)
            return MissingCell(key, "公开数据源暂未提供该指数的 PE（易方达指数直通车与数息路均未覆盖）。");
        var pct = s.Percentile;
        var pe = s.Value!.Value;
        var dev = s.Median is > 0 ? (pe / s.Median.Value - 1) * 100 : (double?)null;
        var src = ValuationSourceName(info);
        var tip = $"{info.Name} 市盈率 PE(TTM) {pe:F2}（来源：{src}，截至 {s.Date:yyyy-MM-dd}）。" +
                  (pct is null
                      ? ""
                      : $"\n{s.PeriodLabel}分位 {pct.Value:F0}%（{s.SampleCount:N0} 个交易日），中位 {s.Median:F2}" +
                        (dev is null ? "" : $"，当前较中位 {UiFormat.SignedPct(dev, 1)}") + "。") +
                  "\n热度分按 PE 相对中位数的偏离折算（±30% 对应 0–100）；点击查看历史曲线。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = pe.ToString("F2", Inv),
            SubText = PercentileLabel(s),
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(ComponentScore(m, key)),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildSpreadCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "spread";
        var s = m.SpreadStats;
        if (s.Value is null)
            return MissingCell(key, "暂无股债利差数据：计算需要该指数的 PE 序列与 10 年期国债收益率。");
        var pct = s.Percentile;
        var tip = $"{info.Name} 股债利差 = 盈利收益率（100 / PE = {100.0 / m.PeStats.Value!.Value:F2}%）− 10 年期国债收益率（{m.TenYearYieldPct:F2}%，{m.TenYearYieldDate:yyyy-MM-dd}）= {s.Value.Value:F2}%。" +
                  (pct is null
                      ? ""
                      : $"\n{s.PeriodLabel}分位 {pct.Value:F0}%（{s.SampleCount:N0} 个交易日，中位 {s.Median:F2}%）：分位越低代表股票相对债券越贵、温度越高。") +
                  "\n热度分 = 100 − 分位；点击查看历史曲线。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = s.Value.Value.ToString("F2", Inv) + "%",
            SubText = PercentileLabel(s),
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct is null ? null : 100 - pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildPositionCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "valuation_position";
        var s = m.PeStats;
        if (s.Percentile is null)
            return MissingCell(key, "暂无 PE 历史，无法计算估值位置。");
        var pct = s.Percentile.Value;
        var tip = $"{info.Name} 估值位置：当前 PE {s.Value:F2} 处于{s.PeriodLabel} PE 历史的 {pct:F0}% 分位（{PositionWord(pct)}；分位越高代表越贵、温度越高）。" +
                  $"\n样本：{s.StartDate:yyyy-MM-dd} 至 {s.Date:yyyy-MM-dd}，共 {s.SampleCount:N0} 个交易日。来源：{ValuationSourceName(info)}。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = pct.ToString("F0", Inv) + "%",
            SubText = $"{PositionWord(pct)} · {s.PeriodLabel}分位",
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildMaDeviationCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "ma_deviation";
        var s = m.MaDeviationStats;
        if (s.Value is null || m.Ma250 is null)
            return MissingCell(key, "日线样本不足 20 个交易日，暂无法计算年线（250 日均线）偏离率。");
        var dev = s.Value.Value;
        var tip = $"{info.Name} 年线偏离率：最新点位较 250 日移动平均线（{m.Ma250:F2}）{(dev >= 0 ? "高" : "低")} {Math.Abs(dev):F2}%（{s.Date:yyyy-MM-dd}）。" +
                  (s.Percentile is null
                      ? ""
                      : $"\n{s.PeriodLabel}分位 {s.Percentile.Value:F0}%（{s.SampleCount:N0} 个交易日，分位越高代表越偏离年线上方）。") +
                  "\n热度分按 ±20% 偏离折算（0–100）；上方为正（红）、下方为负（绿）；点击查看历史曲线。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = UiFormat.SignedPct(dev, 2),
            SubText = PercentileLabel(s),
            TextBrush = UiPalette.ReturnBrush(dev),
            Background = HeatBackground(ComponentScore(m, key)),
            HasValue = true,
            Tip = tip,
        };
    }
}
