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
    /// <summary>Calendar-day annualised return (CAGR) of the visible range; "--" when not computable.</summary>
    public string AnnualizedReturnText { get; init; } = "--";
    public Brush AnnualizedReturnBrush { get; init; } = UiPalette.Muted;
    public string AnnualizedSubText { get; init; } = "按区间首尾点位折算 · 年化（CAGR）";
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

/// <summary>One index row of the valuation table: 股息率 / PB / PE / 股债利差 / 估值位置 / 年线偏离率.</summary>
public sealed class DividendValuationRowUi
{
    public required string IndexId { get; init; }
    public required string Name { get; init; }
    public required string Code { get; init; }
    public required DividendValuationCellUi CellDividendYield { get; init; }
    public required DividendValuationCellUi CellPb { get; init; }
    public required DividendValuationCellUi CellPe { get; init; }
    public required DividendValuationCellUi CellSpread { get; init; }
    public required DividendValuationCellUi CellPosition { get; init; }
    public required DividendValuationCellUi CellMaDeviation { get; init; }
    public IReadOnlyList<DividendValuationCellUi> Cells =>
        [CellDividendYield, CellPb, CellPe, CellSpread, CellPosition, CellMaDeviation];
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

/// <summary>One index's temperature row under the gauge.</summary>
public sealed class DividendTemperatureIndexUi
{
    public required string Name { get; init; }
    public required string TempText { get; init; }
    public required string ZoneLabel { get; init; }
    public required Brush Brush { get; init; }
    public double BarWidth { get; init; }
    public string Note { get; init; } = "";
    public bool HasValue { get; init; }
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

    private readonly DividendSession _session;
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

    private double _temperatureScore = double.NaN;
    private string _temperatureZoneLabel = "数据不足";
    private Brush _temperatureZoneBrush = UiPalette.Flat;
    private string _temperatureScoreText = "--";
    private string _temperatureVerdictText = "正在读取红利估值数据…";
    private IReadOnlyList<DividendTemperatureComponentUi> _temperatureComponents = [];
    private IReadOnlyList<DividendTemperatureIndexUi> _temperatureIndexes = [];
    private string _temperatureNote = "";

    public DividendViewModel(DividendSession session)
    {
        _session = session;
        Eyebrow = "DIVIDEND  ·  红利";
        Title = "红利";
        foreach (var (key, label) in DetailRangeDefs)
            DetailRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncDetailRangeOptions();
        OpenCardCommand = new RelayCommand(p =>
        {
            if (p is not string id || DividendIndexCatalog.All.All(x => x.Id != id)) return;
            _detailIndexId = id;
            IsDetailOpen = true;
            RebuildDetailCard();
        });
        CloseCardCommand = new RelayCommand(_ => IsDetailOpen = false);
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
    public ICommand OpenCardCommand { get; }
    public ICommand CloseCardCommand { get; }
    public ICommand SelectDetailRangeCommand { get; }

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

    // ---- Block 3: dividend thermometer ----
    public double TemperatureScore { get => _temperatureScore; private set => SetProperty(ref _temperatureScore, value); }
    public string TemperatureZoneLabel { get => _temperatureZoneLabel; private set => SetProperty(ref _temperatureZoneLabel, value); }
    public Brush TemperatureZoneBrush { get => _temperatureZoneBrush; private set => SetProperty(ref _temperatureZoneBrush, value); }
    public string TemperatureScoreText { get => _temperatureScoreText; private set => SetProperty(ref _temperatureScoreText, value); }
    public string TemperatureVerdictText { get => _temperatureVerdictText; private set => SetProperty(ref _temperatureVerdictText, value); }
    public IReadOnlyList<DividendTemperatureComponentUi> TemperatureComponents { get => _temperatureComponents; private set => SetProperty(ref _temperatureComponents, value); }
    public IReadOnlyList<DividendTemperatureIndexUi> TemperatureIndexes { get => _temperatureIndexes; private set => SetProperty(ref _temperatureIndexes, value); }
    public string TemperatureNote { get => _temperatureNote; private set => SetProperty(ref _temperatureNote, value); }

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

    private void OnSessionChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        Notice = _session.Notice;
        RebuildCards();
        RebuildValuation();
        if (IsDetailOpen) RebuildDetailCard();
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
        var annualizedSubText = annualized is not null
            ? $"按 {spanDays:F0} 个自然日折算"
            : $"不足 {DividendAnalytics.MinAnnualizeDays} 个自然日不折算";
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
            AnnualizedReturnText = annualized is null ? "--" : UiFormat.SignedPct(annualized.Value, 2),
            AnnualizedReturnBrush = UiPalette.ReturnBrush(annualized),
            AnnualizedSubText = annualizedSubText,
            Tooltip = $"{info.FullName}（{info.Code}）\n{info.Market} · {info.Currency} · {info.Source}{quoteNote}\n" +
                      $"{label}：{bars.Count:N0} 个交易日，区间涨跌 {UiFormat.SignedPct(periodReturn, 2)}，年化收益 {(annualized is null ? "--" : UiFormat.SignedPct(annualized.Value, 2))}（{bars[0].Date:yyyy-MM-dd} → {last.Date:yyyy-MM-dd}，{spanDays:F0} 个自然日），最新点位 {last.Close:F2}（{last.Date:yyyy-MM-dd}）\n" +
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
            AnnualizedSubText = "分时区间不折算年化",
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
        HasValuation = metrics.Any(m => m.Pe is not null || m.Pb is not null || m.DividendYieldPct is not null);
        ValuationDateText = latestValDate is not null
            ? $"估值数据截至 {latestValDate:yyyy-MM-dd}"
            : IsBusy ? "估值数据载入中…" : "暂无估值数据";
        ValuationFetchText = latestFetch is not null ? $"估值更新  {UiFormat.DateTimeText(latestFetch)}" : "估值更新  --";
        ValuationSourceText = "PE 与估值位置：中证指数官方 PE 历史；股息率、PB：韭圈儿指数估值。缺失项以 “—” 显示。";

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
            return new DividendTemperatureIndexUi
            {
                Name = info.Name,
                TempText = r.Temperature is null ? "--" : r.Temperature.Value.ToString("F1", Inv) + "°",
                ZoneLabel = r.ZoneLabel,
                Brush = ZoneBrush(r.ZoneKey),
                BarWidth = r.Temperature is null ? 4 : Math.Max(6, Math.Min(110, r.Temperature.Value / 100.0 * 110)),
                HasValue = r.Temperature is not null,
                Note = r.Temperature is null
                    ? (r.AvailableWeight > 0 ? $"权重 {r.AvailableWeight:F0} · 未纳入" : "无估值 · 未纳入")
                    : r.AvailableWeight < 99.5 ? $"权重 {r.AvailableWeight:F0}" : "",
            };
        }).ToList();

        TemperatureNote =
            "温度 0° 为极冷（极度低估）、100° 为过热（极度高估）；各指标先换算为 0–100 的热度分，再按权重合成。" +
            "SPCLLHCP、HSSCSOY 暂无公开的 PE / PB / 股息率数据，仅有年线偏离率（权重 15，不足 40），不参与合成；" +
            "东证红利低波、中证A500红利低波缺股息率与 PB，按可用指标权重（70）归一化后计入。";
    }

    private static DividendValuationRowUi BuildValuationRow(DividendIndexInfo info, DividendValuationMetrics m) => new()
    {
        IndexId = info.Id,
        Name = info.Name,
        Code = info.Code,
        CellDividendYield = BuildDividendYieldCell(info, m),
        CellPb = BuildPbCell(info, m),
        CellPe = BuildPeCell(info, m),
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

    private static string PeriodLabel(DividendValuationMetrics m)
    {
        if (m.PeStartDate is null || m.PeDate is null) return "历史";
        var years = (m.PeDate.Value - m.PeStartDate.Value).TotalDays / 365.25;
        return years >= 9.4 ? "10年" : $"近{years:F1}年";
    }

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
        if (m.DividendYieldPct is null)
            return MissingCell(key, "公开数据源暂未提供该指数的股息率（中证官方仅公开 PE 历史；韭圈儿仅覆盖中证红利低波与红利低波100）。");
        var pct = m.DividendYieldPercentile;
        var avg = m.DividendYieldAverage;
        var tip = $"{info.Name} 股息率 {m.DividendYieldPct.Value:F2}%" +
                  (pct is null ? "" : $"，近 10 年分位 {pct.Value:F0}%（分位越高代表股息率越高、估值越冷）") +
                  (avg is null ? "" : $"，10 年均值 {avg.Value:F2}%") +
                  $"。来源：韭圈儿指数估值，截至 {m.ValuationDate:yyyy-MM-dd}。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = m.DividendYieldPct.Value.ToString("F2", Inv) + "%",
            SubText = pct is null ? "" : $"10年分位 {pct.Value:F0}%",
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct is null ? null : 100 - pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildPbCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "pb";
        if (m.Pb is null)
            return MissingCell(key, "公开数据源暂未提供该指数的市净率（中证官方仅公开 PE 历史；韭圈儿仅覆盖中证红利低波与红利低波100）。");
        var pct = m.PbPercentile;
        var tip = $"{info.Name} 市净率 PB {m.Pb.Value:F2}" +
                  (pct is null ? "" : $"，近 10 年分位 {pct.Value:F0}%（分位越高代表越贵）") +
                  (m.PbAverage is null ? "" : $"，10 年均值 {m.PbAverage.Value:F2}") +
                  $"。来源：韭圈儿指数估值，截至 {m.ValuationDate:yyyy-MM-dd}。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = m.Pb.Value.ToString("F2", Inv),
            SubText = pct is null ? "" : $"10年分位 {pct.Value:F0}%",
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildPeCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "pe";
        if (m.Pe is null)
            return MissingCell(key, "暂未取得该指数的 PE 数据：中证官方 PE 历史仅覆盖四只中证系指数，标普与恒生指数暂无公开接口。");
        var period = PeriodLabel(m);
        var tip = $"{info.Name} 市盈率 PE {m.Pe.Value:F2}（中证指数有限公司官方口径），{period}中位数 {m.PeMedian:F2}。" +
                  $"\n子项显示 {period}中位数；热度分按 PE 相对中位数的偏离折算（±30% 对应 0–100）。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = m.Pe.Value.ToString("F2", Inv),
            SubText = m.PeMedian is null ? $"中位 --" : $"{period}中位 {m.PeMedian.Value.ToString("F2", Inv)}",
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(ComponentScore(m, key)),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildSpreadCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "spread";
        if (m.EquityBondSpreadPct is null)
            return MissingCell(key, "暂无股债利差数据：计算需要该指数的 PE 历史与 10 年期国债收益率（标普与恒生指数暂无公开 PE）。");
        var pct = m.EquityBondSpreadPercentile;
        var period = PeriodLabel(m);
        var tip = $"{info.Name} 股债利差 = 盈利收益率（1/PE = {100.0 / m.Pe!.Value:F2}%）− 10 年期国债收益率（{m.TenYearYieldPct:F2}%，{m.TenYearYieldDate:yyyy-MM-dd}）= {m.EquityBondSpreadPct.Value:F2}%。" +
                  (pct is null ? "" : $"\n{period}分位 {pct.Value:F0}%：分位越低代表股票相对债券越贵、温度越高。");
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = m.EquityBondSpreadPct.Value.ToString("F2", Inv) + "%",
            SubText = pct is null ? "" : $"分位 {pct.Value:F0}%",
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct is null ? null : 100 - pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildPositionCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "valuation_position";
        if (m.PePercentile is null)
            return MissingCell(key, "暂无 PE 历史，无法计算估值位置（标普与恒生指数暂无公开 PE 数据）。");
        var pct = m.PePercentile.Value;
        var period = PeriodLabel(m);
        var tip = $"{info.Name} 估值位置：当前 PE {m.Pe:F2} 处于{period} PE 历史的 {pct:F0}% 分位（{PositionWord(pct)}；分位越高代表越贵、温度越高）。" +
                  $"\n样本：{m.PeStartDate:yyyy-MM-dd} 至 {m.PeDate:yyyy-MM-dd}，共 {m.PeSampleDays:N0} 个交易日。来源：中证指数有限公司。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = pct.ToString("F0", Inv) + "%",
            SubText = $"{PositionWord(pct)} · {period}分位",
            TextBrush = UiPalette.Ink,
            Background = HeatBackground(pct),
            HasValue = true,
            Tip = tip,
        };
    }

    private static DividendValuationCellUi BuildMaDeviationCell(DividendIndexInfo info, DividendValuationMetrics m)
    {
        const string key = "ma_deviation";
        if (m.PriceToMa250Pct is null)
            return MissingCell(key, "日线样本不足 20 个交易日，暂无法计算年线（250 日均线）偏离率。");
        var dev = m.PriceToMa250Pct.Value;
        var tip = $"{info.Name} 年线偏离率：最新点位较 250 日移动平均线（{m.Ma250:F2}）{(dev >= 0 ? "高" : "低")} {Math.Abs(dev):F2}%（{m.PriceDate:yyyy-MM-dd}）。" +
                  "\n热度分按 ±20% 偏离折算（0–100）；上方为正（红）、下方为负（绿）。";
        return new DividendValuationCellUi
        {
            MetricKey = key,
            Text = UiFormat.SignedPct(dev, 2),
            SubText = $"年线 {m.Ma250:F2}",
            TextBrush = UiPalette.ReturnBrush(dev),
            Background = HeatBackground(ComponentScore(m, key)),
            HasValue = true,
            Tip = tip,
        };
    }
}
