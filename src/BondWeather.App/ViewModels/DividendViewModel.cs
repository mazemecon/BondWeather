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

/// <summary>One indicator card of the selected index (mirrors the 黄金估值 cards).</summary>
public sealed class DividendValuationIndicatorUi
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public string HeatText { get; init; } = "";
    public double HeatScore { get; init; }
    public required string Note { get; init; }
    public required string Hint { get; init; }
    public required Brush Accent { get; init; }
    public bool HasValue { get; init; }
}

/// <summary>Indicator detail popup: latest reading, fixed 10-year window stats and history curve (mirrors 黄金估值).</summary>
public sealed class DividendValuationDetailUi
{
    public required string IndexId { get; init; }
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string IndexLine { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string HeatText { get; init; }
    public required string WindowText { get; init; }
    public required string RangeText { get; init; }
    public required string StatsText { get; init; }
    public required string Footnote { get; init; }
    public required IReadOnlyList<ChartPoint> Points { get; init; }
    public required Brush Accent { get; init; }
    public bool HasChart => Points.Count > 1;
    public string ChartMessage { get; init; } = "暂无历史数据";
}

/// <summary>One weighted component of the 红利温度计 (an indicator of the selected index, or an index of the composite).</summary>
public sealed class DividendTemperatureComponentUi
{
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string HeatText { get; init; }
    public double HeatScore { get; init; }
    public required string ContributionText { get; init; }
    public required string Hint { get; init; }
    public required Brush Accent { get; init; }
    public bool Available { get; init; }
}

/// <summary>
/// 红利 page. Three blocks: (1) 红利指数走势 — six compact intraday-only cards;
/// clicking a card opens the detail popup with the full daily history (分时 / 近1月
/// … 近10年 / 全部); (2) 红利估值 — mirrors 黄金估值: one selected index at a time
/// (switcher chips at the top right) showing its seven weighted indicators as
/// clickable cards with heat bars and a history-curve popup; (3) 红利温度计 —
/// mirrors 金价温度计: gauge + weighted component list + history curve for the
/// composite or any single index (switcher chips at the top right). All maths
/// lives in <see cref="DividendAnalytics"/> and <see cref="DividendValuationAnalytics"/>;
/// this class only formats it.
/// </summary>
public sealed class DividendViewModel : PageViewModelBase
{
    private const string CompositeKey = "composite";

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly (string Key, string Label)[] DetailRangeDefs =
    [
        (DividendAnalytics.IntradayRangeKey, "分时"),
        ("1m", "近1月"), ("3m", "近3月"), ("6m", "近6月"),
        ("1y", "近1年"), ("3y", "近3年"), ("5y", "近5年"), ("10y", "近10年"), ("all", "全部"),
    ];

    // 估值指标详情弹窗的历史曲线观察区间：只过滤曲线展示范围，不改变分位、热度与温度。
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

    // ---- Block 2: 红利估值 (one selected index) ----
    private string _valuationIndexId = DividendIndexCatalog.All[0].Id;
    private IReadOnlyList<DividendValuationIndicatorUi> _valuationIndicators = [];
    private bool _hasValuation;
    private string _valuationVerdictText = "红利估值载入中…";
    private string _valuationNote =
        "按七项指标合成单只指数的红利估值读数与综合温度（权重合计 100%，指标卡按权重从高到低排列）：估值位置 20%、股息率 20%、股债利差 20%、" +
        "年线偏离率 15%、PE 10%、PB 10%、ROE 5%。每项按近 10 年滚动分位（历史不足按全部可得数据）换算为 0–100° 热度" +
        "（股息率、股债利差、ROE 为「越高越冷」，按 100 − 分位反向计分；年线偏离率按 ±20%、PE 按相对中位 ±30% 线性折算），" +
        "缺失项自动剔除并重新归一化权重；SPCLLHCP、HSSCSOY 无 ROE，去掉 ROE 一项、指数权重仍按 100% 计。" +
        "右上角切换查看不同指数，点击指标卡查看历史曲线。";
    private string _valuationSourceText = "";
    private string _valuationDateText = "估值数据载入中…";
    private string _valuationFetchText = "估值更新  --";
    private IReadOnlyList<DividendValuationMetrics> _metrics = [];
    private DividendTemperatureSummary _summary = DividendTemperatureSummary.Empty;

    // ---- Valuation indicator detail popup ----
    private string? _valuationDetailKey;
    private bool _isValuationDetailOpen;
    private DividendValuationDetailUi? _valuationDetail;
    private string _valuationDetailRangeKey = "10y";

    // ---- Block 3: 红利温度计 (composite or one selected index) ----
    private string _temperatureIndexKey = CompositeKey;
    private double _temperatureScore = double.NaN;
    private string _temperatureZoneLabel = "数据不足";
    private Brush _temperatureZoneBrush = UiPalette.Flat;
    private string _temperatureScoreText = "--";
    private string _temperatureScoreLabel = "当前红利温度";
    private string _temperatureVerdictText = "红利温度计载入中…";
    private string _temperatureComment = "红利温度由红利估值的七项指标加权得到：0° 代表便宜（低估），100° 代表昂贵（高估）。";
    private string _temperatureEmptyText = "正在载入红利估值指标…";
    private string _temperatureBadgeText = "载入中";
    private string _temperatureSourceLine = "";
    private IReadOnlyList<DividendTemperatureComponentUi> _temperatureComponents = [];
    private string _temperatureRangeKey = "10y";
    private List<DividendMetricPoint> _temperatureHistoryAll = [];
    private IReadOnlyList<ChartPoint> _temperatureHistoryPoints = [];
    private string _temperatureHistoryRangeText = "";
    private string _temperatureHistoryStats = "";
    private bool _hasThermometerHistory;
    private double _coldThreshold = 40;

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
        foreach (var (key, label, _) in ValuationDetailRangeDefs)
            ValuationDetailRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncValuationDetailRangeOptions();
        foreach (var info in DividendIndexCatalog.All)
        {
            ValuationIndexOptions.Add(new OptionUi { Key = info.Id, Label = info.Name });
            TemperatureIndexOptions.Add(new OptionUi { Key = info.Id, Label = info.Name });
        }
        TemperatureIndexOptions.Insert(0, new OptionUi { Key = CompositeKey, Label = "综合" });
        SyncValuationIndexOptions();
        SyncTemperatureIndexOptions();
        foreach (var (key, label) in new[] { ("5y", "近5年"), ("10y", "近10年"), ("all", "全部") })
            TemperatureRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncTemperatureRangeOptions();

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
            if (p is not string key || MetaOf(key) is null) return;
            if (FindMetrics(_valuationIndexId) is not { } m || !HasDisplayValue(m, key)) return;
            _valuationDetailKey = key;
            IsValuationDetailOpen = true;
            RebuildValuationDetail();
        });
        CloseValuationDetailCommand = new RelayCommand(_ =>
        {
            IsValuationDetailOpen = false;
            _valuationDetailKey = null;
            ValuationDetail = null;
        });
        SelectValuationDetailRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _valuationDetailRangeKey) return;
            if (ValuationDetailRangeDefs.All(r => r.Key != key)) return;
            _valuationDetailRangeKey = key;
            SyncValuationDetailRangeOptions();
            RebuildValuationDetail();
        });
        SelectValuationIndexCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _valuationIndexId) return;
            if (DividendIndexCatalog.All.All(x => x.Id != key)) return;
            _valuationIndexId = key;
            SyncValuationIndexOptions();
            RebuildValuationView();
        });
        SelectTemperatureIndexCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _temperatureIndexKey) return;
            if (key != CompositeKey && DividendIndexCatalog.All.All(x => x.Id != key)) return;
            _temperatureIndexKey = key;
            SyncTemperatureIndexOptions();
            RebuildTemperatureView();
        });
        SelectTemperatureRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _temperatureRangeKey) return;
            if (TemperatureRangeOptions.All(o => o.Key != key)) return;
            _temperatureRangeKey = key;
            SyncTemperatureRangeOptions();
            ApplyTemperatureHistory();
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
    public ObservableCollection<OptionUi> ValuationDetailRangeOptions { get; } = [];
    public ObservableCollection<OptionUi> ValuationIndexOptions { get; } = [];
    public ObservableCollection<OptionUi> TemperatureIndexOptions { get; } = [];
    public ObservableCollection<OptionUi> TemperatureRangeOptions { get; } = [];
    public ICommand OpenCardCommand { get; }
    public ICommand CloseCardCommand { get; }
    public ICommand SelectDetailRangeCommand { get; }
    public ICommand OpenValuationDetailCommand { get; }
    public ICommand CloseValuationDetailCommand { get; }
    public ICommand SelectValuationDetailRangeCommand { get; }
    public ICommand SelectValuationIndexCommand { get; }
    public ICommand SelectTemperatureIndexCommand { get; }
    public ICommand SelectTemperatureRangeCommand { get; }

    // ---- Block 1: intraday trend cards ----
    public IReadOnlyList<DividendIndexCardUi> Cards { get => _cards; private set => SetProperty(ref _cards, value); }
    public string BadgeText { get => _badgeText; private set => SetProperty(ref _badgeText, value); }
    public string SnapshotLine { get => _snapshotLine; private set => SetProperty(ref _snapshotLine, value); }
    public string FetchedLine { get => _fetchedLine; private set => SetProperty(ref _fetchedLine, value); }

    // ---- Detail popup ----
    public bool IsDetailOpen { get => _isDetailOpen; private set => SetProperty(ref _isDetailOpen, value); }
    public DividendIndexCardUi? DetailCard { get => _detailCard; private set => SetProperty(ref _detailCard, value); }
    public string DetailRangeLabel => DetailRangeDefs.FirstOrDefault(r => r.Key == _detailRangeKey).Label ?? "近1年";

    // ---- Block 2: valuation cards (one selected index) ----
    public IReadOnlyList<DividendValuationIndicatorUi> ValuationIndicators
    {
        get => _valuationIndicators;
        private set
        {
            if (!SetProperty(ref _valuationIndicators, value)) return;
            Raise(nameof(HasValuation));
        }
    }
    public bool HasValuation { get => _hasValuation; private set => SetProperty(ref _hasValuation, value); }
    public string ValuationVerdictText { get => _valuationVerdictText; private set => SetProperty(ref _valuationVerdictText, value); }
    public string ValuationNote { get => _valuationNote; private set => SetProperty(ref _valuationNote, value); }
    public string ValuationDateText { get => _valuationDateText; private set => SetProperty(ref _valuationDateText, value); }
    public string ValuationFetchText { get => _valuationFetchText; private set => SetProperty(ref _valuationFetchText, value); }
    public string ValuationSourceText { get => _valuationSourceText; private set => SetProperty(ref _valuationSourceText, value); }
    public string ValuationIndexId => _valuationIndexId;

    // ---- Valuation indicator detail popup ----
    public bool IsValuationDetailOpen { get => _isValuationDetailOpen; private set => SetProperty(ref _isValuationDetailOpen, value); }
    public DividendValuationDetailUi? ValuationDetail { get => _valuationDetail; private set => SetProperty(ref _valuationDetail, value); }

    // ---- Block 3: dividend thermometer (composite or one selected index) ----
    public double TemperatureScore
    {
        get => _temperatureScore;
        private set
        {
            if (!SetProperty(ref _temperatureScore, value)) return;
            Raise(nameof(HasThermometer));
        }
    }
    public bool HasThermometer => !double.IsNaN(_temperatureScore);
    public string TemperatureZoneLabel { get => _temperatureZoneLabel; private set => SetProperty(ref _temperatureZoneLabel, value); }
    public Brush TemperatureZoneBrush { get => _temperatureZoneBrush; private set => SetProperty(ref _temperatureZoneBrush, value); }
    public string TemperatureScoreText { get => _temperatureScoreText; private set => SetProperty(ref _temperatureScoreText, value); }
    public string TemperatureScoreLabel { get => _temperatureScoreLabel; private set => SetProperty(ref _temperatureScoreLabel, value); }
    public string TemperatureVerdictText { get => _temperatureVerdictText; private set => SetProperty(ref _temperatureVerdictText, value); }
    public string TemperatureComment { get => _temperatureComment; private set => SetProperty(ref _temperatureComment, value); }
    public string TemperatureEmptyText { get => _temperatureEmptyText; private set => SetProperty(ref _temperatureEmptyText, value); }
    public string TemperatureBadgeText { get => _temperatureBadgeText; private set => SetProperty(ref _temperatureBadgeText, value); }
    public string TemperatureSourceLine { get => _temperatureSourceLine; private set => SetProperty(ref _temperatureSourceLine, value); }
    public IReadOnlyList<DividendTemperatureComponentUi> TemperatureComponents
    {
        get => _temperatureComponents;
        private set
        {
            if (!SetProperty(ref _temperatureComponents, value)) return;
            Raise(nameof(HasTemperatureComponents));
        }
    }
    public bool HasTemperatureComponents => _temperatureComponents.Count > 0;
    public string TemperatureIndexKey => _temperatureIndexKey;

    // ---- Temperature history (composite or selected index) ----
    public IReadOnlyList<ChartPoint> TemperatureHistoryPoints { get => _temperatureHistoryPoints; private set => SetProperty(ref _temperatureHistoryPoints, value); }
    public string TemperatureHistoryRangeText { get => _temperatureHistoryRangeText; private set => SetProperty(ref _temperatureHistoryRangeText, value); }
    public string TemperatureHistoryStats { get => _temperatureHistoryStats; private set => SetProperty(ref _temperatureHistoryStats, value); }
    public bool HasThermometerHistory { get => _hasThermometerHistory; private set => SetProperty(ref _hasThermometerHistory, value); }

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

    private void SyncValuationDetailRangeOptions()
    {
        foreach (var option in ValuationDetailRangeOptions) option.IsSelected = option.Key == _valuationDetailRangeKey;
    }

    private void SyncValuationIndexOptions()
    {
        foreach (var option in ValuationIndexOptions) option.IsSelected = option.Key == _valuationIndexId;
    }

    private void SyncTemperatureIndexOptions()
    {
        foreach (var option in TemperatureIndexOptions) option.IsSelected = option.Key == _temperatureIndexKey;
    }

    private void SyncTemperatureRangeOptions()
    {
        foreach (var option in TemperatureRangeOptions) option.IsSelected = option.Key == _temperatureRangeKey;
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
    // Block 2 + 3: 红利估值 (one index at a time) and 红利温度计 (综合 / 单只指数)
    // =====================================================================================

    private static readonly Brush ZoneIce = UiPalette.Freeze("#3D7EA6");
    private static readonly Brush ZoneCold = UiPalette.Freeze("#2F948A");
    private static readonly Brush ZoneNeutral = UiPalette.Freeze("#A9852F");
    private static readonly Brush ZoneWarm = UiPalette.Freeze("#D2783C");
    private static readonly Brush ZoneHot = UiPalette.Freeze("#C94D38");

    private static Brush ZoneBrush(string zoneKey) => zoneKey switch
    {
        "ice" => ZoneIce,
        "cold" => ZoneCold,
        "neutral" => ZoneNeutral,
        "warm" => ZoneWarm,
        "hot" => ZoneHot,
        _ => UiPalette.Flat,
    };

    private static (string Label, Brush Brush, string Verdict, string Comment) ZoneInfo(string zoneKey) => zoneKey switch
    {
        "ice" => ("冰点 · 极度低估", ZoneIce, "红利冰点 · 极度低估",
            "红利温度处于冰点：股息率与股债利差处于历史高位、估值与价格偏离整体偏低，红利资产相对便宜，可作为长期配置的观察窗口。"),
        "cold" => ("偏冷 · 低估", ZoneCold, "红利偏冷 · 低估",
            "红利温度偏冷：股息率、股债利差与盈利质量等估值指标整体处于历史偏低区间，红利资产性价比较高。"),
        "neutral" => ("中性", ZoneNeutral, "红利中性 · 估值均衡",
            "红利温度处于历史中枢附近：估值位置、股息率、股债利差与价格趋势信号多空均衡，红利资产定价大致合理，适合均衡配置或定投。"),
        "warm" => ("偏热 · 高估", ZoneWarm, "红利偏热 · 高估",
            "红利温度偏热：PE / PB 估值位置偏高、年线偏离度走阔而股息率与股债利差收窄，红利资产估值处于历史偏高区间，追高的性价比下降。"),
        "hot" => ("过热 · 极度高估", ZoneHot, "红利过热 · 极度高估",
            "红利温度过热：估值与价格偏离共振走高，股息率与股债利差被压缩至历史低位；一旦盈利或利率环境变化，回调风险较大。"),
        _ => ("数据不足", UiPalette.Flat, "红利温度数据不足",
            "可用指标权重合计不足 40，暂不给出红利温度。"),
    };

    private sealed record IndicatorMeta(
        string Key, string Name, string Kind, string Direction, string Scoring, string Hint, string Metric, double Weight, string Unit);

    private static class IndicatorCatalog
    {
        // Ordered by descending weight (20 / 20 / 20 / 15 / 10 / 10 / 5) so the card grid
        // and thermometer component list read from the heaviest weight (ties keep the model order).
        public static readonly IReadOnlyList<IndicatorMeta> All =
        [
            new("valuation_position", "估值位置", "估值水平", "越高越热",
                "正向计分（值越高温度越高：热度 = 分位）",
                "PE(TTM) 处于近 10 年分位越高 → 估值越贵 → 温度越高",
                "PE(TTM) 在近 10 年滚动窗口中的分位（曲线为 PE(TTM) 序列）",
                DividendValuationAnalytics.WeightValuationPosition, "交易日"),
            new("dividend_yield", "股息率", "估值水平", "越高越冷",
                "反向计分（值越高温度越低：热度 = 100 − 分位）",
                "股息率越高 → 分红回报越厚、估值越冷 → 温度越低",
                "股息率 = 近 12 个月现金分红 / 指数点位（%）",
                DividendValuationAnalytics.WeightDividendYield, "交易日"),
            new("spread", "股债利差", "估值水平", "越高越冷",
                "反向计分（值越高温度越低：热度 = 100 − 分位）",
                "股债利差越高 → 股票相对债券越便宜 → 温度越低",
                "股债利差 = 盈利收益率（100 / PE）− 10 年期国债收益率（%）",
                DividendValuationAnalytics.WeightSpread, "交易日"),
            new("ma_deviation", "年线偏离率", "价格趋势", "越高越热",
                "正向计分（偏离越高温度越高：热度按 ±20% 线性折算）",
                "最新点位相对 250 日均线偏离越高 → 价格越过热 → 温度越高",
                "年线偏离率 = 最新点位 / 250 日移动平均线 − 1（%）",
                DividendValuationAnalytics.WeightMaDeviation, "交易日"),
            new("pe", "PE", "估值水平", "越高越热",
                "正向计分（PE 越高温度越高：热度按相对中位 ±30% 线性折算）",
                "市盈率 PE(TTM) 相对近 10 年中位越高 → 估值越贵 → 温度越高",
                "市盈率 PE(TTM)；温度计按相对近 10 年中位数的偏离计分（±30% 对应 0–100°）",
                DividendValuationAnalytics.WeightPe, "交易日"),
            new("pb", "PB", "估值水平", "越高越热",
                "正向计分（值越高温度越高：热度 = 分位）",
                "市净率 PB(LF) 分位越高 → 估值越贵 → 温度越高",
                "市净率 PB(LF)；分位越高代表估值越贵",
                DividendValuationAnalytics.WeightPb, "交易日"),
            new("roe", "ROE", "盈利质量", "越高越冷",
                "反向计分（值越高温度越低：热度 = 100 − 分位）",
                "ROE 处于历史高位 → 盈利质量越强、安全边际越足 → 温度越低",
                "净资产收益率 ROE = 近四个报告期归母净利润 / 归母净资产（季度报告期值，%）",
                DividendValuationAnalytics.WeightRoe, "报告期"),
        ];
    }

    private static IndicatorMeta? MetaOf(string key) => IndicatorCatalog.All.FirstOrDefault(m => m.Key == key);

    private DividendValuationMetrics? FindMetrics(string indexId) =>
        _metrics.FirstOrDefault(m => m.IndexId == indexId);

    private static DividendIndicatorStats StatsFor(DividendValuationMetrics m, string key) => key switch
    {
        "valuation_position" or "pe" => m.PeStats,
        "dividend_yield" => m.DividendYieldStats,
        "pb" => m.PbStats,
        "roe" => m.RoeStats,
        "spread" => m.SpreadStats,
        _ => m.MaDeviationStats,
    };

    private static double? HeatOf(DividendValuationMetrics m, string key) =>
        m.Components.FirstOrDefault(c => c.Key == key)?.Score;

    private static bool HasDisplayValue(DividendValuationMetrics m, string key)
    {
        var stats = StatsFor(m, key);
        return key == "valuation_position" ? stats.Percentile is not null : stats.Value is not null;
    }

    private static string WindowPhrase(string label) => label.StartsWith("近", StringComparison.Ordinal) ? label : "近" + label;

    private static string PositionWord(double percentile) => percentile switch
    {
        < 20 => "很低",
        < 40 => "偏低",
        < 60 => "适中",
        < 80 => "偏高",
        _ => "很高",
    };

    private static string FormatValue(string key, double value) => key switch
    {
        "dividend_yield" or "spread" or "roe" => value.ToString("F2", Inv) + "%",
        "ma_deviation" => UiFormat.SignedPct(value, 2),
        _ => value.ToString("F2", Inv),
    };

    private static string CardValueText(DividendValuationMetrics m, IndicatorMeta meta, DividendIndicatorStats stats)
    {
        if (meta.Key == "valuation_position")
            return stats.Percentile is null ? "—" : stats.Percentile.Value.ToString("F0", Inv) + "%";
        return stats.Value is null ? "—" : FormatValue(meta.Key, stats.Value.Value);
    }

    private static string CardPercentileText(DividendValuationMetrics m, IndicatorMeta meta, DividendIndicatorStats stats)
    {
        if (meta.Key == "valuation_position")
        {
            if (stats.Percentile is not { } pct) return "样本不足";
            return stats.Value is not { } pe ? PositionWord(pct) : $"{PositionWord(pct)} · PE {pe.ToString("F2", Inv)}";
        }
        return stats.Percentile is null
            ? "样本不足"
            : $"{WindowPhrase(stats.PeriodLabel)}分位 {stats.Percentile.Value.ToString("F0", Inv)}%";
    }

    private static string HeatLabel(double? score) => score is null ? "" : $"热度 {score.Value.ToString("0", Inv)}°";

    /// <summary>Sum of the base weights of the available indicators (95 when ROE is the only gap).</summary>
    private static double AvailableBaseWeight(DividendValuationMetrics m) =>
        m.Components.Where(c => c.Score is not null).Sum(c => c.Weight);

    /// <summary>Effective weight (in percent) of one indicator after renormalising over the available weights.</summary>
    private static double EffectiveWeight(DividendValuationMetrics m, IndicatorMeta meta)
    {
        var available = AvailableBaseWeight(m);
        return available > 0 ? meta.Weight / available * 100 : 0;
    }

    private static string WeightText(DividendValuationMetrics m, IndicatorMeta meta)
    {
        var text = $"权重 {meta.Weight.ToString("0", Inv)}%";
        var comp = m.Components.FirstOrDefault(c => c.Key == meta.Key);
        if (comp is null || comp.Score is null) return text;
        var effective = EffectiveWeight(m, meta);
        return Math.Abs(effective - meta.Weight) > 0.05
            ? $"{text}（有效 {effective.ToString("0", Inv)}%）"
            : text;
    }

    private static string ValuationSourceName(DividendIndexInfo info) =>
        !string.IsNullOrWhiteSpace(info.XushiluCode) ? "数息路（平安指数口径）" : "易方达指数直通车";

    // ---- Block 2: 红利估值 ----

    private void RebuildValuation()
    {
        var yields = _session.GetTenYearYields();
        var metrics = new List<DividendValuationMetrics>(DividendIndexCatalog.All.Count);
        DateTime? latestFetch = null;
        foreach (var info in DividendIndexCatalog.All)
        {
            var raw = _session.GetValuation(info.Id);
            var series = _session.GetSeries(info.Id);
            metrics.Add(DividendValuationAnalytics.Evaluate(info, raw, series?.Points ?? [], yields));
            if (raw is not null && raw.FetchedAt != default && (latestFetch is null || raw.FetchedAt > latestFetch))
                latestFetch = raw.FetchedAt;
        }
        _metrics = metrics;
        _summary = DividendValuationAnalytics.Summarize(metrics);

        ValuationFetchText = latestFetch is not null ? $"估值更新  {UiFormat.DateTimeText(latestFetch)}" : "估值更新  --";
        ValuationSourceText =
            "数据来源：易方达指数直通车（H30269、931446、930955、932422、HSSCSOY 的 PE / PB / 股息率 / ROE）· " +
            "数息路（SPCLLHCP 的 PE / PB / 股息率，平安指数口径）· 中证指数有限公司（日线）· CNBC（SPCLLHCP / HSSCSOY 日线）· 10 年期国债收益率（股债利差）。" +
            "七项权重合计 100%（估值位置 20%、股息率 20%、股债利差 20%、年线偏离率 15%、PE 10%、PB 10%、ROE 5%），指标卡按权重从高到低排列；" +
            "分位与中位按近 10 年滚动窗口（历史不足按全部可得数据）计算；SPCLLHCP、HSSCSOY 无 ROE，去掉 ROE 一项、指数权重仍按 100% 计；点击任意指标卡查看历史曲线。";

        RebuildValuationView();
        RebuildTemperatureView();
    }

    private void RebuildValuationView()
    {
        var info = DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _valuationIndexId) ?? DividendIndexCatalog.All[0];
        var m = FindMetrics(info.Id);
        if (m is null)
        {
            ValuationIndicators = [];
            HasValuation = false;
            ValuationVerdictText = IsBusy ? "正在计算红利估值…" : "暂无红利估值数据";
            ValuationDateText = IsBusy ? "估值数据载入中…" : "暂无估值数据";
            return;
        }

        var sourceName = ValuationSourceName(info);
        var cards = new List<DividendValuationIndicatorUi>(IndicatorCatalog.All.Count);
        foreach (var meta in IndicatorCatalog.All)
            cards.Add(BuildValuationCard(m, meta, sourceName));
        ValuationIndicators = cards;
        var available = cards.Count(c => c.HasValue);
        HasValuation = available > 0;

        if (m.Temperature is null)
        {
            ValuationVerdictText = IsBusy
                ? "正在计算红利估值…"
                : $"{info.Name}（{info.Code}）可用指标权重不足 40，暂不给出温度（{available}/{IndicatorCatalog.All.Count} 项指标可用）";
        }
        else
        {
            var (zoneLabel, _, _, _) = ZoneInfo(m.ZoneKey);
            var roeGap = m.Components.FirstOrDefault(c => c.Key == "roe") is { Score: null };
            ValuationVerdictText =
                $"{info.Name}（{info.Code}）综合温度 {m.Temperature.Value.ToString("F1", Inv)}° · {zoneLabel}" +
                $"（{available}/{IndicatorCatalog.All.Count} 项指标可用{(roeGap ? "，无 ROE 按其余六项归一化" : "")}）";
        }
        ValuationDateText = m.ValuationDate is { } vd ? $"估值数据截至 {vd:yyyy-MM-dd}" : (IsBusy ? "估值数据载入中…" : "暂无估值数据");
    }

    private static DividendValuationIndicatorUi BuildValuationCard(DividendValuationMetrics m, IndicatorMeta meta, string sourceName)
    {
        var stats = StatsFor(m, meta.Key);
        var score = HeatOf(m, meta.Key);
        var hasValue = HasDisplayValue(m, meta.Key);
        if (!hasValue)
        {
            return new DividendValuationIndicatorUi
            {
                Key = meta.Key,
                Name = meta.Name,
                Role = $"{meta.Direction} · {WeightText(m, meta)}",
                ValueText = "—",
                PercentileText = "样本不足",
                HeatText = "",
                HeatScore = 0,
                Note = meta.Key == "roe" ? $"{sourceName} · 暂无公开 ROE 数据" : $"{sourceName} · 暂无公开数据",
                Hint = meta.Hint,
                Accent = UiPalette.Flat,
                HasValue = false,
            };
        }
        return new DividendValuationIndicatorUi
        {
            Key = meta.Key,
            Name = meta.Name,
            Role = $"{meta.Direction} · {WeightText(m, meta)}",
            ValueText = CardValueText(m, meta, stats),
            PercentileText = CardPercentileText(m, meta, stats),
            HeatText = HeatLabel(score),
            HeatScore = score ?? 0,
            Note = $"{sourceName} · 最新 {stats.Date:yyyy-MM-dd} · 样本 {stats.SampleCount:N0} {meta.Unit}",
            Hint = meta.Hint,
            Accent = score is null ? UiPalette.Flat : ZoneBrush(DividendValuationAnalytics.ZoneKeyFor(score.Value)),
            HasValue = true,
        };
    }

    // ---- Valuation indicator detail popup ----

    private void RebuildValuationDetail()
    {
        if (_valuationDetailKey is null || MetaOf(_valuationDetailKey) is not { } meta ||
            DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _valuationIndexId) is not { } info ||
            FindMetrics(info.Id) is not { } m || !HasDisplayValue(m, meta.Key))
        {
            ValuationDetail = null;
            return;
        }

        var stats = StatsFor(m, meta.Key);
        var score = HeatOf(m, meta.Key);
        var range = ValuationDetailRangeDefs.FirstOrDefault(r => r.Key == _valuationDetailRangeKey);
        var rangeLabel = range.Label ?? "全部";
        var years = range.Years;
        var series = stats.Series;
        var lastDate = series.Count > 0 ? series[^1].Date : DateTime.MinValue;
        var cutoff = years > 0 ? lastDate.AddYears(-years) : DateTime.MinValue;
        var selected = years > 0 ? series.Where(p => p.Date >= cutoff).ToList() : series.ToList();
        if (selected.Count == 0 && series.Count > 0) selected = series.ToList();

        var points = new List<ChartPoint>(selected.Count);
        var tooltipLabel = meta.Key is "valuation_position" or "pe" ? "PE(TTM)" : meta.Name;
        foreach (var p in selected)
        {
            points.Add(new ChartPoint(p.Date, p.Value, p.Value,
                TooltipLabel: tooltipLabel,
                TooltipValue: FormatValue(meta.Key, p.Value)));
        }

        var rangeText = "";
        var statsText = "";
        if (selected.Count > 0)
        {
            var highest = selected.MaxBy(p => p.Value)!;
            var lowest = selected.MinBy(p => p.Value)!;
            var average = selected.Average(p => p.Value);
            rangeText = $"{rangeLabel} · {selected[0].Date:yyyy-MM} 至 {selected[^1].Date:yyyy-MM}  ·  {selected.Count:N0} {meta.Unit}";
            statsText = $"区间最高 {FormatValue(meta.Key, highest.Value)}（{highest.Date:yyyy-MM-dd}）  ·  最低 {FormatValue(meta.Key, lowest.Value)}（{lowest.Date:yyyy-MM-dd}）  ·  均值 {FormatValue(meta.Key, average)}";
        }

        var windowText = stats.StartDate is { } start && stats.Date is not null && stats.WindowMin is { } wmin &&
                         stats.WindowMax is { } wmax && stats.Median is { } median
            ? $"{WindowPhrase(stats.PeriodLabel)}窗口（{start:yyyy-MM-dd} 起）：最低 {FormatValue(meta.Key, wmin)}  ·  中位 {FormatValue(meta.Key, median)}  ·  最高 {FormatValue(meta.Key, wmax)}  ·  样本 {stats.SampleCount:N0} {meta.Unit}"
            : $"{WindowPhrase(stats.PeriodLabel)}窗口样本不足";
        var contribution = m.Components.FirstOrDefault(c => c.Key == meta.Key)?.Contribution;
        var footerContribution = score is null
            ? "该指标暂不参与指数温度合成。"
            : $"热度 {score.Value.ToString("0", Inv)}° × 有效权重 {EffectiveWeight(m, meta).ToString("0", Inv)}% = 对指数温度的贡献 {(contribution ?? 0).ToString("0.0", Inv)}°。";

        ValuationDetail = new DividendValuationDetailUi
        {
            IndexId = info.Id,
            Key = meta.Key,
            Name = meta.Name,
            Role = $"{meta.Kind} · {meta.Scoring}",
            IndexLine = $"{info.Name}（{info.Code} · {info.Market}） · 最新观测 {stats.Date:yyyy-MM-dd}",
            ValueText = CardValueText(m, meta, stats),
            PercentileText = stats.Percentile is null
                ? "样本不足"
                : $"{WindowPhrase(stats.PeriodLabel)}分位 {stats.Percentile.Value.ToString("F0", Inv)}%",
            HeatText = HeatLabel(score),
            WindowText = windowText,
            RangeText = rangeText,
            StatsText = statsText,
            Points = points,
            Accent = score is null ? UiPalette.Flat : ZoneBrush(DividendValuationAnalytics.ZoneKeyFor(score.Value)),
            Footnote =
                $"指标口径：{meta.Metric}。{meta.Hint}。分位与热度固定按近 10 年滚动窗口计算（历史不足按全部可得数据，{meta.Unit}），不随观察区间变化；" +
                $"观察区间只切换下方历史曲线的展示范围。{footerContribution}",
        };
    }

    // ---- Block 3: 红利温度计 ----

    private void RebuildTemperatureView()
    {
        if (_temperatureIndexKey == CompositeKey)
        {
            RebuildCompositeTemperature();
            return;
        }
        var info = DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _temperatureIndexKey);
        if (info is null)
        {
            _temperatureIndexKey = CompositeKey;
            SyncTemperatureIndexOptions();
            RebuildCompositeTemperature();
            return;
        }
        RebuildIndexTemperature(info);
    }

    private void RebuildCompositeTemperature()
    {
        var summary = _summary;
        var included = summary.Indexes.Where(x => x.Temperature is not null).ToList();
        TemperatureScore = summary.Score ?? double.NaN;
        TemperatureZoneLabel = summary.Score is null ? "数据不足" : summary.ZoneLabel;
        TemperatureZoneBrush = ZoneBrush(summary.ZoneKey);
        TemperatureScoreText = summary.Score is null ? "--" : $"{summary.Score.Value.ToString("F1", Inv)}°";
        TemperatureScoreLabel = "当前红利温度";
        var (_, _, verdict, comment) = ZoneInfo(summary.ZoneKey);
        TemperatureVerdictText = summary.Score is null
            ? (IsBusy ? "正在读取红利估值数据…" : "红利温度数据不足")
            : verdict;
        TemperatureComment = summary.Score is null
            ? "综合温度需要至少一只指数具备足够估值指标（可用指标权重合计不少于 40）。"
            : $"{comment} 综合 {summary.IncludedCount}/{summary.TotalCount} 只指数，按各指数可用指标权重（合计 {summary.IncludedWeight:F0}）加权平均。";
        TemperatureEmptyText = IsBusy ? "正在载入红利估值指标…" : "暂无足够的红利估值数据：需至少一只指数具备足够历史样本（可用指标权重合计不少于 40）。";
        var valuations = DividendIndexCatalog.All.Select(x => _session.GetValuation(x.Id)).ToList();
        var allCached = valuations.All(v => v?.IsFromCache == true);
        TemperatureBadgeText = IsBusy && summary.Score is null ? "载入中" : allCached ? "缓存 · 红利估值" : "指标加权 · 实时估值";

        var totalWeight = summary.IncludedWeight;
        var rows = new List<DividendTemperatureComponentUi>(included.Count);
        foreach (var idx in included)
        {
            var info = DividendIndexCatalog.Get(idx.IndexId);
            var temp = idx.Temperature!.Value;
            var share = totalWeight > 0 ? idx.AvailableWeight / totalWeight : 0;
            var (zoneLabel, zoneBrush, _, _) = ZoneInfo(idx.ZoneKey);
            rows.Add(new DividendTemperatureComponentUi
            {
                Name = info.Name,
                Role = $"{info.Code} · 权重 {(share * 100).ToString("0.0", Inv)}%",
                ValueText = $"{temp.ToString("F1", Inv)}°",
                PercentileText = zoneLabel,
                HeatText = $"热度 {temp.ToString("0", Inv)}°",
                HeatScore = temp,
                ContributionText = $"贡献 {(temp * share).ToString("0.0", Inv)}°",
                Hint = $"{info.FullName} · {info.Market} · 七项指标合成单指数温度",
                Accent = zoneBrush,
                Available = true,
            });
        }
        TemperatureComponents = rows;
        _temperatureHistoryAll = DividendValuationAnalytics.BuildCompositeHistory(_metrics);
        ApplyTemperatureHistory();
        var dates = _metrics.Where(m => m.ValuationDate is not null).Select(m => m.ValuationDate!.Value).ToList();
        TemperatureSourceLine = TemperatureSource(dates.Count > 0 ? dates.Max() : null);
    }

    private void RebuildIndexTemperature(DividendIndexInfo info)
    {
        var m = FindMetrics(info.Id);
        TemperatureScoreLabel = "当前指数温度";
        if (m is null)
        {
            TemperatureScore = double.NaN;
            TemperatureZoneLabel = "数据不足";
            TemperatureZoneBrush = UiPalette.Flat;
            TemperatureScoreText = "--";
            TemperatureVerdictText = IsBusy ? "正在计算红利温度…" : "红利估值数据不足";
            TemperatureComment = "该指数暂无估值数据。";
            TemperatureEmptyText = IsBusy ? "正在载入红利估值指标…" : "暂无足够的红利估值数据：需可用指标权重合计不少于 40。";
            TemperatureBadgeText = IsBusy ? "载入中" : "暂无数据";
            TemperatureComponents = [];
            _temperatureHistoryAll = [];
            ApplyTemperatureHistory();
            TemperatureSourceLine = TemperatureSource(null);
            return;
        }

        var temp = m.Temperature;
        TemperatureScore = temp ?? double.NaN;
        TemperatureZoneLabel = temp is null ? "数据不足" : m.ZoneLabel;
        TemperatureZoneBrush = ZoneBrush(m.ZoneKey);
        TemperatureScoreText = temp is null ? "--" : $"{temp.Value.ToString("F1", Inv)}°";
        var (zoneLabel, _, _, comment) = ZoneInfo(m.ZoneKey);
        TemperatureVerdictText = temp is null
            ? $"{info.Name} 可用指标权重不足 40"
            : $"{info.Name} {zoneLabel}";
        TemperatureComment = temp is null
            ? "该指数可用指标权重合计不足 40，暂不给出温度。"
            : comment;
        TemperatureEmptyText = IsBusy ? "正在载入红利估值指标…" : "该指数暂无足够的估值数据（可用指标权重合计不少于 40）。";
        TemperatureBadgeText = IsBusy && temp is null
            ? "载入中"
            : _session.GetValuation(info.Id)?.IsFromCache == true ? "缓存 · 红利估值" : "指标加权 · 实时估值";

        var rows = new List<DividendTemperatureComponentUi>(IndicatorCatalog.All.Count);
        foreach (var meta in IndicatorCatalog.All)
        {
            var score = HeatOf(m, meta.Key);
            if (score is null) continue;
            var stats = StatsFor(m, meta.Key);
            var comp = m.Components.FirstOrDefault(c => c.Key == meta.Key);
            rows.Add(new DividendTemperatureComponentUi
            {
                Name = meta.Name,
                Role = $"{meta.Direction} · {WeightText(m, meta)}",
                ValueText = CardValueText(m, meta, stats),
                PercentileText = CardPercentileText(m, meta, stats),
                HeatText = HeatLabel(score),
                HeatScore = score.Value,
                ContributionText = $"贡献 {(comp?.Contribution ?? 0).ToString("0.0", Inv)}°",
                Hint = meta.Hint,
                Accent = ZoneBrush(DividendValuationAnalytics.ZoneKeyFor(score.Value)),
                Available = true,
            });
        }
        TemperatureComponents = rows;
        _temperatureHistoryAll = m.TemperatureHistory.ToList();
        ApplyTemperatureHistory();
        TemperatureSourceLine = TemperatureSource(m.ValuationDate);
    }

    private static string TemperatureSource(DateTime? asOf)
    {
        var asOfText = asOf is { } d && d != default ? $"  ·  截至 {d:yyyy-MM-dd}" : "";
        return "数据来源：易方达指数直通车（H30269、931446、930955、932422、HSSCSOY 的 PE / PB / 股息率 / ROE）· " +
               "数息路（SPCLLHCP 的 PE / PB / 股息率）· 中证指数有限公司 / CNBC（指数日线）· 10 年期国债收益率（股债利差）" +
               $"{asOfText}  ·  七项权重合计 100%（估值位置 20%、股息率 20%、股债利差 20%、年线偏离率 15%、PE 10%、PB 10%、ROE 5%）；" +
               "分项按权重从高到低排列；温度按近 10 年滚动分位计算，观察区间只切换历史温度的展示范围；" +
               "曲线位于寒冷刻度线以下的部分以蓝色显示。";
    }

    private void ApplyTemperatureHistory()
    {
        var history = _temperatureHistoryAll;
        if (history.Count < 2)
        {
            TemperatureHistoryPoints = [];
            TemperatureHistoryRangeText = "";
            TemperatureHistoryStats = "";
            HasThermometerHistory = false;
            return;
        }
        var years = _temperatureRangeKey switch { "5y" => 5, "10y" => 10, _ => 0 };
        var cutoff = years > 0 ? history[^1].Date.AddYears(-years) : DateTime.MinValue;
        var window = years > 0 ? history.Where(p => p.Date >= cutoff).ToList() : history.ToList();
        if (window.Count < 2) window = history.ToList();
        var composite = _temperatureIndexKey == CompositeKey;
        var info = composite ? null : DividendIndexCatalog.All.FirstOrDefault(x => x.Id == _temperatureIndexKey);
        var label = composite ? "红利综合温度" : $"{info?.Name} 温度";
        TemperatureHistoryPoints = window
            .Select(p => new ChartPoint(p.Date, p.Value, p.Value,
                TooltipLabel: label, TooltipValue: p.Value.ToString("F1", Inv) + "°"))
            .ToList();
        HasThermometerHistory = true;
        var highest = window.MaxBy(p => p.Value)!;
        var lowest = window.MinBy(p => p.Value)!;
        var average = window.Average(p => p.Value);
        TemperatureHistoryRangeText = $"{window[0].Date:yyyy-MM} 至 {window[^1].Date:yyyy-MM}  ·  {window.Count:N0} 个交易日";
        TemperatureHistoryStats = $"区间最高 {highest.Value.ToString("F1", Inv)}°（{highest.Date:yyyy-MM-dd}）  ·  最低 {lowest.Value.ToString("F1", Inv)}°（{lowest.Date:yyyy-MM-dd}）  ·  均值 {average.ToString("F1", Inv)}°";
    }
}
