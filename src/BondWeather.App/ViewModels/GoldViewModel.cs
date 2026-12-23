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

/// <summary>One 黄金估值 indicator card (latest value / percentile / heat).</summary>
public sealed class GoldValuationIndicatorUi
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

/// <summary>One weighted component of the 金价温度计 (name / weight / score / contribution).</summary>
public sealed class GoldTemperatureComponentUi
{
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string WeightText { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string HeatText { get; init; }
    public required double HeatScore { get; init; }
    public required string ScoreText { get; init; }
    public required string ContributionText { get; init; }
    public required string Hint { get; init; }
    public required Brush Accent { get; init; }
    public required Brush BarBrush { get; init; }
    public double BarWidth { get; init; }
    public bool Available { get; init; }
}

/// <summary>Valuation indicator detail popup: latest reading, fixed 10-year percentile and history curve.</summary>
public sealed class GoldValuationDetailUi
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string HeatText { get; init; }
    public required string LatestText { get; init; }
    public required string WindowText { get; init; }
    public required string WindowStatsText { get; init; }
    public required string RangeText { get; init; }
    public required string StatsText { get; init; }
    public required string Footnote { get; init; }
    public required IReadOnlyList<ChartPoint> Points { get; init; }
    public required Brush Accent { get; init; }
    public bool HasChart => Points.Count > 1;
    public string ChartMessage { get; init; } = "暂无历史数据";
}

/// <summary>
/// 黄金 page: 金价走势 (default 分时, switchable daily ranges and 现货黄金 / 沪金主连),
/// 黄金估值 (eleven indicators in a three-layer model ranked inside a rolling 10-year
/// window) and 金价温度计 (weighted 0–100° composite of the eleven indicators). All
/// numbers come from <see cref="GoldValuationAnalytics"/>; this class only formats them.
/// </summary>
public sealed class GoldViewModel : PageViewModelBase
{
    private const string IntradayKey = "intraday";
    private const string MarketXau = "xau";
    private const string MarketShfe = "shfe";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Brush ZoneFrozen = UiPalette.Freeze("#3E78A0");
    private static readonly Brush ZoneCool = UiPalette.Freeze("#4E8F9E");
    private static readonly Brush ZoneNeutral = UiPalette.Freeze("#B08A3E");
    private static readonly Brush ZoneWarm = UiPalette.Freeze("#D4843F");
    private static readonly Brush ZoneHot = UiPalette.Freeze("#C9503E");
    private static readonly Brush PriceAccent = UiPalette.Freeze("#C08A45");

    private static readonly (string Key, string Label)[] PriceMarketDefs =
    [
        (MarketXau, "现货黄金 XAU"),
        (MarketShfe, "沪金主连 AU"),
    ];

    private static readonly (string Key, string Label)[] PriceRangeDefs =
    [
        (IntradayKey, "分时"),
        ("1m", "近1月"), ("3m", "近3月"), ("6m", "近6月"),
        ("1y", "近1年"), ("3y", "近3年"), ("5y", "近5年"), ("10y", "近10年"), ("all", "全部"),
    ];

    private static readonly (string Key, string Label)[] TemperatureRangeDefs =
    [
        ("5y", "近5年"), ("10y", "近10年"), ("all", "全部"),
    ];

    private static readonly (string Key, string Label, int Years)[] DetailRangeDefs =
    [
        ("1y", "近1年", 1), ("3y", "近3年", 3), ("5y", "近5年", 5), ("10y", "近10年", 10), ("all", "全部", 0),
    ];

    private sealed record IndicatorMeta(string Key, string Name, string Kind, string Direction, string Hint, string Source);

    // Kept in descending weight order so the card grid reads left-to-right, top-to-bottom
    // from the heaviest weight to the lightest (ties keep the layer order).
    private static readonly IndicatorMeta[] Catalog =
    [
        new(GoldIndicatorKeys.GoldAiscRatio, "金价 / 开采成本 AISC", "市场估值", "越高越热",
            "金价 ÷ 全球金矿平均 AISC 越高 → 相对开采成本越贵、越偏离成本支撑 → 温度越高",
            "现货黄金 ÷ 世界黄金协会 WGC / Metals Focus 全球金矿季度平均 AISC（美元/盎司）"),
        new(GoldIndicatorKeys.RealYield, "美债10年期实际利率", "宏观定价", "越低越热",
            "10年期TIPS实际利率越低 → 持有黄金的机会成本越低 → 温度越高",
            "美国财政部 10 年期实际收益率曲线（10 YR）"),
        new(GoldIndicatorKeys.DollarIndex, "美元指数", "宏观定价", "越低越热",
            "美元指数越弱 → 以美元计价的黄金相对越贵 → 温度越高",
            "美联储 H.10 名义广义美元指数（日度，FRED DTWEXBGS 同源）"),
        new(GoldIndicatorKeys.GoldOilRatio, "金油比", "宏观定价", "越高越热",
            "金油比越高 → 黄金相对原油越强 → 温度越高",
            "现货黄金 ÷ WTI 原油期货（新浪财经）"),
        new(GoldIndicatorKeys.GoldCopperRatio, "金铜比", "需求避险", "越高越热",
            "金铜比越高 → 黄金相对铜越强 → 温度越高",
            "现货黄金 ÷ COMEX 铜期货（新浪财经，美元/磅）"),
        new(GoldIndicatorKeys.TrendDeviation, "长期趋势偏离度", "市场估值", "越高越热",
            "金价相对 3 年均线偏离越高 → 价格越过热 → 温度越高",
            "现货黄金日线相对 3 年移动均线的偏离（%）"),
        new(GoldIndicatorKeys.RealGoldPrice, "黄金实际价格分位", "市场估值", "越高越热",
            "金价 ÷ 美国 CPI 的实际价格越高 → 黄金越贵 → 温度越高",
            "现货黄金月末价 ÷ 美国 CPI（IMF，2010=100）"),
        new(GoldIndicatorKeys.GeopoliticalRisk, "全球地缘政治风险", "需求避险", "越高越冷",
            "GPR 地缘政治风险越高 → 避险需求越强、黄金越值得买入 → 温度越低（反向计分）",
            "Caldara & Iacoviello 地缘政治风险指数（月度）"),
        new(GoldIndicatorKeys.CftcNetLong, "CFTC 投机净多头", "市场估值", "越高越热",
            "COMEX 黄金非商业净多头越高 → 投机仓位越拥挤 → 温度越高",
            "CFTC COT（COMEX 黄金 088691，周度，Tradingster 整理）"),
        new(GoldIndicatorKeys.CentralBankBuying, "全球央行净购金", "需求避险", "越高越冷",
            "全球央行季度净购金越多 → 黄金越值得买入 → 温度越低（反向计分）",
            "世界黄金协会 WGC 季度黄金需求（Central banks，吨）"),
        new(GoldIndicatorKeys.EtfFlow, "黄金 ETF 资金流", "市场估值", "越高越热",
            "SPDR 黄金 ETF 月度净流入越多 → 资金热度越高 → 温度越高",
            "SPDR Gold Shares（GLD）月度持仓变化（吨）"),
    ];

    private readonly GoldSession _session;
    private readonly AppSettings _settings;

    private string _priceMarketKey = MarketXau;
    private string _priceRangeKey = IntradayKey;
    private IReadOnlyList<ChartPoint> _priceChartPoints = [];
    private double _priceBaseline = double.NaN;
    private string _priceText = "--";
    private string _priceChangeText = "--";
    private Brush _priceChangeBrush = UiPalette.Flat;
    private string _priceUpdatedText = "行情载入中";
    private string _priceRangeText = "分时 · 等待数据";
    private string _priceChartMessage = "正在载入金价数据…";
    private string _priceSourceText = "新浪财经 · 现货黄金 XAU/USD（美元/盎司）";
    private string _priceUnitText = "美元/盎司";
    private string _badgeText = "载入中";
    private string _snapshotLine = "现货黄金  --";
    private string _fetchedLine = "本机快照  --";

    private IReadOnlyList<GoldValuationIndicatorUi> _valuationIndicators = [];
    private string _valuationVerdictText = "黄金估值载入中…";
    private string _valuationNote =
        "按三层十一项模型加权合成金价温度（权重合计 100%，指标卡按权重从高到低排列）：宏观定价环境 35%（美元指数 15%、金油比 10%、美债10年期实际利率 10%）、" +
        "需求与避险环境 15%（金铜比 10%、全球地缘政治风险 GPR 3%、全球央行净购金 2%）、" +
        "市场估值与交易状态 50%（金价 / 开采成本 AISC 30%、长期趋势偏离度 10%、黄金实际价格分位 5%、CFTC 投机净多头 3%、黄金 ETF 资金流 2%）。" +
        "每项按近 10 年滚动分位换算为 0–100° 热度" +
        "（实际利率、美元指数为「越低越热」，全球央行净购金、地缘政治风险为「越高越冷」，均按 100 − 分位反向计分），缺失项自动剔除并重新归一化权重。";
    private string _valuationSourceText = "";
    private string _valuationDateText = "";

    private double _temperatureScore = double.NaN;
    private string _temperatureZoneLabel = "数据不足";
    private Brush _temperatureZoneBrush = UiPalette.Flat;
    private string _temperatureScoreText = "--";
    private string _temperatureVerdictText = "等待黄金估值数据";
    private string _temperatureComment =
        "金价温度由黄金估值的三层十一项指标加权得到：0° 代表偏冷（估值与拥挤度低），100° 代表过热（估值偏高、交易拥挤）。";
    private IReadOnlyList<GoldTemperatureComponentUi> _temperatureComponents = [];
    private string _temperatureEmptyText = "正在载入黄金价格与估值指标…";
    private string _temperatureBadgeText = "载入中";
    private string _temperatureSourceLine = "";
    private double _coldThreshold;

    private string _temperatureRangeKey = "10y";
    private List<ThermometerHistoryPoint> _historyAll = [];
    private IReadOnlyList<ChartPoint> _temperatureHistoryPoints = [];
    private string _temperatureHistoryRangeText = "";
    private string _temperatureHistoryStats = "";
    private bool _hasThermometerHistory;

    private bool _isValuationDetailOpen;
    private string? _valuationDetailKey;
    private string _valuationDetailRangeKey = "10y";
    private GoldValuationDetailUi? _valuationDetail;
    private IReadOnlyList<ChartPoint> _valuationDetailPoints = [];

    // Cached analytics result (recomputed only when a price/macro series changes).
    private string _analysisKey = "";
    private GoldValuationResult? _analysisResult;
    private List<ThermometerHistoryPoint> _analysisHistory = [];

    public GoldViewModel(GoldSession session, AppSettings settings)
    {
        _session = session;
        _settings = settings;
        _coldThreshold = Math.Clamp(Math.Round(settings.GoldThermometerColdThreshold), 0, 100);
        Eyebrow = "GOLD  ·  黄金";
        Title = "黄金";
        Subtitle = "金价走势 · 黄金估值 · 金价温度计";

        foreach (var (key, label) in PriceMarketDefs)
            PriceMarketOptions.Add(new OptionUi { Key = key, Label = label });
        SyncPriceMarketOptions();
        SelectPriceMarketCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _priceMarketKey) return;
            if (PriceMarketDefs.All(x => x.Key != key)) return;
            _priceMarketKey = key;
            SyncPriceMarketOptions();
            RebuildPriceChart();
        });

        foreach (var (key, label) in PriceRangeDefs)
            PriceRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncPriceRangeOptions();
        SelectPriceRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _priceRangeKey) return;
            if (PriceRangeDefs.All(x => x.Key != key)) return;
            _priceRangeKey = key;
            SyncPriceRangeOptions();
            RebuildPriceChart();
        });

        foreach (var (key, label) in TemperatureRangeDefs)
            TemperatureRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncTemperatureRangeOptions();
        SelectTemperatureRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _temperatureRangeKey) return;
            if (TemperatureRangeDefs.All(x => x.Key != key)) return;
            _temperatureRangeKey = key;
            SyncTemperatureRangeOptions();
            ApplyTemperatureRange();
        });

        foreach (var (key, label, _) in DetailRangeDefs)
            ValuationDetailRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncValuationDetailRangeOptions();
        OpenValuationDetailCommand = new RelayCommand(p =>
        {
            if (p is not string key || Catalog.All(x => x.Key != key)) return;
            if (_analysisResult?.Find(key) is null) return;
            _valuationDetailKey = key;
            IsValuationDetailOpen = true;
            RebuildValuationDetail();
        });
        CloseValuationDetailCommand = new RelayCommand(_ => IsValuationDetailOpen = false);
        SelectValuationDetailRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _valuationDetailRangeKey) return;
            if (DetailRangeDefs.All(r => r.Key != key)) return;
            _valuationDetailRangeKey = key;
            SyncValuationDetailRangeOptions();
            RebuildValuationDetail();
        });

        _session.Changed += (_, _) => OnSessionChanged();
        RebuildAll();
    }

    // ---- Block 1: 金价走势 ----
    public ObservableCollection<OptionUi> PriceMarketOptions { get; } = [];
    public ICommand SelectPriceMarketCommand { get; }
    public ObservableCollection<OptionUi> PriceRangeOptions { get; } = [];
    public ICommand SelectPriceRangeCommand { get; }

    public IReadOnlyList<ChartPoint> PriceChartPoints
    {
        get => _priceChartPoints;
        private set
        {
            if (!SetProperty(ref _priceChartPoints, value)) return;
            Raise(nameof(HasPriceChart));
        }
    }
    public bool HasPriceChart => _priceChartPoints.Count > 1;
    public double PriceBaseline { get => _priceBaseline; private set => SetProperty(ref _priceBaseline, value); }
    public string PriceText { get => _priceText; private set => SetProperty(ref _priceText, value); }
    public string PriceChangeText { get => _priceChangeText; private set => SetProperty(ref _priceChangeText, value); }
    public Brush PriceChangeBrush { get => _priceChangeBrush; private set => SetProperty(ref _priceChangeBrush, value); }
    public string PriceUpdatedText { get => _priceUpdatedText; private set => SetProperty(ref _priceUpdatedText, value); }
    public string PriceRangeText { get => _priceRangeText; private set => SetProperty(ref _priceRangeText, value); }
    public string PriceChartMessage { get => _priceChartMessage; private set => SetProperty(ref _priceChartMessage, value); }
    public string PriceSourceText { get => _priceSourceText; private set => SetProperty(ref _priceSourceText, value); }
    public string PriceUnitText { get => _priceUnitText; private set => SetProperty(ref _priceUnitText, value); }
    public string BadgeText { get => _badgeText; private set => SetProperty(ref _badgeText, value); }
    public string SnapshotLine { get => _snapshotLine; private set => SetProperty(ref _snapshotLine, value); }
    public string FetchedLine { get => _fetchedLine; private set => SetProperty(ref _fetchedLine, value); }
    public Brush PriceChartAccent => PriceAccent;

    // ---- Block 2: 黄金估值 ----
    public IReadOnlyList<GoldValuationIndicatorUi> ValuationIndicators
    {
        get => _valuationIndicators;
        private set
        {
            if (!SetProperty(ref _valuationIndicators, value)) return;
            Raise(nameof(HasValuation));
        }
    }
    public bool HasValuation => _valuationIndicators.Any(x => x.HasValue);
    public string ValuationVerdictText { get => _valuationVerdictText; private set => SetProperty(ref _valuationVerdictText, value); }
    public string ValuationNote { get => _valuationNote; private set => SetProperty(ref _valuationNote, value); }
    public string ValuationSourceText { get => _valuationSourceText; private set => SetProperty(ref _valuationSourceText, value); }
    public string ValuationDateText { get => _valuationDateText; private set => SetProperty(ref _valuationDateText, value); }

    // ---- Block 3: 金价温度计 ----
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
    public string TemperatureVerdictText { get => _temperatureVerdictText; private set => SetProperty(ref _temperatureVerdictText, value); }
    public string TemperatureComment { get => _temperatureComment; private set => SetProperty(ref _temperatureComment, value); }
    public IReadOnlyList<GoldTemperatureComponentUi> TemperatureComponents
    {
        get => _temperatureComponents;
        private set
        {
            if (!SetProperty(ref _temperatureComponents, value)) return;
            Raise(nameof(HasTemperatureComponents));
        }
    }
    public bool HasTemperatureComponents => _temperatureComponents.Count > 0;
    public string TemperatureEmptyText { get => _temperatureEmptyText; private set => SetProperty(ref _temperatureEmptyText, value); }
    public string TemperatureBadgeText { get => _temperatureBadgeText; private set => SetProperty(ref _temperatureBadgeText, value); }
    public string TemperatureSourceLine { get => _temperatureSourceLine; private set => SetProperty(ref _temperatureSourceLine, value); }

    // ---- Temperature history ----
    public ObservableCollection<OptionUi> TemperatureRangeOptions { get; } = [];
    public ICommand SelectTemperatureRangeCommand { get; }
    public IReadOnlyList<ChartPoint> TemperatureHistoryPoints { get => _temperatureHistoryPoints; private set => SetProperty(ref _temperatureHistoryPoints, value); }
    public string TemperatureHistoryRangeText { get => _temperatureHistoryRangeText; private set => SetProperty(ref _temperatureHistoryRangeText, value); }
    public string TemperatureHistoryStats { get => _temperatureHistoryStats; private set => SetProperty(ref _temperatureHistoryStats, value); }
    public bool HasThermometerHistory { get => _hasThermometerHistory; private set => SetProperty(ref _hasThermometerHistory, value); }

    // ---- Valuation detail popup ----
    public ObservableCollection<OptionUi> ValuationDetailRangeOptions { get; } = [];
    public ICommand OpenValuationDetailCommand { get; }
    public ICommand CloseValuationDetailCommand { get; }
    public ICommand SelectValuationDetailRangeCommand { get; }
    public bool IsValuationDetailOpen { get => _isValuationDetailOpen; private set => SetProperty(ref _isValuationDetailOpen, value); }
    public string? ValuationDetailKey => _valuationDetailKey;
    public GoldValuationDetailUi? ValuationDetail { get => _valuationDetail; private set => SetProperty(ref _valuationDetail, value); }
    public IReadOnlyList<ChartPoint> ValuationDetailPoints { get => _valuationDetailPoints; private set => SetProperty(ref _valuationDetailPoints, value); }

    public double ColdThreshold
    {
        get => _coldThreshold;
        set
        {
            var clamped = Math.Clamp(Math.Round(value), 0, 100);
            if (!SetProperty(ref _coldThreshold, clamped)) return;
            Raise(nameof(ColdThresholdText));
            _settings.GoldThermometerColdThreshold = clamped;
            _settings.Save();
        }
    }

    public string ColdThresholdText => $"{_coldThreshold:0}°";

    public Task EnsureLoadedAsync()
    {
        if (_session.HasLoadedOnce && !_session.IsBusy)
        {
            RebuildAll();
            return Task.CompletedTask;
        }
        return _session.IsBusy ? Task.CompletedTask : _session.RefreshAllAsync(includeIntraday: true);
    }

    /// <summary>
    /// 60-second loop: poll only the intraday gold quote during the trading week.
    /// Spot gold trades continuously from Monday morning to Saturday morning (Beijing time).
    /// </summary>
    public Task AutoRefreshAsync()
    {
        if (!IsGoldQuoteRefreshDue(BeijingClock.Now)) return Task.CompletedTask;
        return _session.RefreshRealtimeAsync(includeIntraday: true);
    }

    /// <summary>3-hour background refresh of the daily gold history and macro inputs.</summary>
    public Task RefreshHistoryAsync() => _session.RefreshHistoryAsync();

    public override Task RefreshAsync() => _session.RefreshAllAsync(includeIntraday: true);

    private static bool IsGoldQuoteRefreshDue(DateTime now) => now.DayOfWeek switch
    {
        DayOfWeek.Sunday => false,
        DayOfWeek.Saturday => now.Hour < 6,
        DayOfWeek.Monday => now.Hour >= 6,
        _ => true,
    };

    private void SyncPriceMarketOptions()
    {
        foreach (var option in PriceMarketOptions) option.IsSelected = option.Key == _priceMarketKey;
    }

    private void SyncPriceRangeOptions()
    {
        foreach (var option in PriceRangeOptions) option.IsSelected = option.Key == _priceRangeKey;
    }

    private void SyncTemperatureRangeOptions()
    {
        foreach (var option in TemperatureRangeOptions) option.IsSelected = option.Key == _temperatureRangeKey;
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
        RebuildAll();
        if (IsValuationDetailOpen) RebuildValuationDetail();
    }

    private void RebuildAll()
    {
        RebuildPriceChart();

        var inputs = _session.Inputs;
        var key = BuildInputKey(inputs);
        if (key != _analysisKey || _analysisResult is null)
        {
            _analysisResult = GoldValuationAnalytics.Analyze(inputs);
            _analysisHistory = GoldValuationAnalytics.BuildHistory(inputs);
            _analysisKey = key;
        }
        var result = _analysisResult;
        RebuildValuation(result, inputs);
        RebuildTemperature(result, inputs);
    }

    private static string BuildInputKey(GoldInputs inputs) => string.Join("|",
        Stamp(inputs.GoldDaily, p => p.Date, p => p.Close),
        Stamp(inputs.RealYield, p => p.Date, p => p.Value),
        Stamp(inputs.DollarIndex, p => p.Date, p => p.Value),
        Stamp(inputs.WtiOil, p => p.Date, p => p.Value),
        Stamp(inputs.Copper, p => p.Date, p => p.Value),
        Stamp(inputs.CentralBankDemand, p => p.Date, p => p.Value),
        Stamp(inputs.GeopoliticalRisk, p => p.Date, p => p.Value),
        Stamp(inputs.UsCpi, p => p.Date, p => p.Value),
        Stamp(inputs.Aisc, p => p.Date, p => p.Value),
        Stamp(inputs.EtfFlow, p => p.Date, p => p.Value),
        Stamp(inputs.CftcNetLong, p => p.Date, p => p.Value));

    private static string Stamp<T>(IReadOnlyList<T> list, Func<T, DateTime> date, Func<T, double> value) =>
        list.Count == 0
            ? "0"
            : $"{list.Count}:{date(list[^1]):yyyyMMdd}:{value(list[^1]).ToString("R", Inv)}";

    // =====================================================================================
    // Block 1: 金价走势 (国际现货黄金 XAU / 沪金主连)
    // =====================================================================================

    private void RebuildPriceChart()
    {
        var inputs = _session.Inputs;
        var isShfe = _priceMarketKey == MarketShfe;
        var intraday = isShfe ? inputs.ShanghaiIntraday : inputs.Intraday;
        var daily = isShfe ? inputs.ShanghaiGoldDaily : inputs.GoldDaily;
        var preClose = isShfe ? inputs.ShanghaiIntradayPreClose : inputs.IntradayPreClose;
        var name = isShfe ? "沪金主连" : "现货黄金";
        var unit = isShfe ? "元/克" : "美元/盎司";
        var quoteUnit = isShfe ? "元" : "美元";
        var source = isShfe
            ? "新浪财经 · 沪金主连 AU0（元/克）"
            : "新浪财经 · 现货黄金 XAU/USD（美元/盎司）";
        PriceUnitText = unit;
        PriceSourceText = source;

        var price = double.NaN;
        double? changePct = null;
        var diff = double.NaN;
        var updatedText = "";
        if (intraday.Count > 0)
        {
            var last = intraday[^1];
            price = last.Price;
            if (preClose > 0)
            {
                changePct = (price / preClose - 1) * 100;
                diff = price - preClose;
            }
            updatedText = $"分时更新 {last.Time:MM-dd HH:mm}";
        }
        else if (daily.Count > 0)
        {
            var last = daily[^1];
            price = last.Close;
            if (daily.Count > 1 && daily[^2].Close > 0)
            {
                changePct = (price / daily[^2].Close - 1) * 100;
                diff = price - daily[^2].Close;
            }
            updatedText = $"收盘 {last.Date:yyyy-MM-dd}";
        }

        if (double.IsNaN(price))
        {
            PriceText = "--";
            PriceChangeText = "--";
            PriceChangeBrush = UiPalette.Flat;
            PriceUpdatedText = _session.IsBusy ? "正在载入金价…" : "暂无金价";
            SnapshotLine = $"{name}  --";
        }
        else
        {
            PriceText = price.ToString("N2", Inv);
            PriceChangeText = changePct is null
                ? "--"
                : $"{UiFormat.Signed(diff, 2)}  {UiFormat.SignedPct(changePct)}";
            PriceChangeBrush = UiPalette.ReturnBrush(changePct);
            PriceUpdatedText = updatedText;
            SnapshotLine = $"{name}  {price.ToString("N2", Inv)} {unit}  {UiFormat.SignedPct(changePct)}";
        }

        FetchedLine = inputs.FetchedAt == default
            ? "本机快照  --"
            : $"本机快照  {UiFormat.DateTimeText(inputs.FetchedAt)}";
        BadgeText = _session.IsBusy && intraday.Count == 0 && daily.Count == 0
            ? "载入中"
            : _session.IsFromCache ? $"缓存 · {name}" : $"实时 · {name}";

        var label = PriceRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label ?? "分时";
        var points = new List<ChartPoint>();
        var baseline = double.NaN;
        var rangeText = "";
        var message = "";
        if (_priceRangeKey == IntradayKey)
        {
            if (intraday.Count > 1)
            {
                foreach (var p in intraday)
                {
                    double? pct = preClose > 0 ? (p.Price / preClose - 1) * 100 : null;
                    points.Add(new ChartPoint(p.Time, p.Price, p.Price,
                        DailyReturnPct: pct, TooltipLabel: name,
                        TooltipValue: p.Price.ToString("F2", Inv) + " " + quoteUnit));
                }
                baseline = preClose > 0 ? preClose : double.NaN;
                rangeText = $"分时 · {intraday[0].Time:HH:mm}–{intraday[^1].Time:HH:mm} · {intraday.Count} 个点";
            }
            else
            {
                message = _session.IsBusy ? "正在载入金价分时…" : $"暂无{name}分时数据";
            }
        }
        else if (daily.Count > 1)
        {
            var lastDate = daily[^1].Date;
            var cutoff = RangeCutoff(_priceRangeKey, lastDate);
            var start = 0;
            while (start < daily.Count && daily[start].Date < cutoff) start++;
            if (start >= daily.Count - 1) start = Math.Max(0, daily.Count - 2);
            var firstClose = daily[start].Close;
            for (var i = start; i < daily.Count; i++)
            {
                var item = daily[i];
                double? dayRet = i > 0 && daily[i - 1].Close > 0
                    ? (item.Close / daily[i - 1].Close - 1) * 100
                    : null;
                double? cum = firstClose > 0 ? (item.Close / firstClose - 1) * 100 : null;
                points.Add(new ChartPoint(item.Date, item.Close, item.Close,
                    DailyReturnPct: dayRet, CumulativeReturnPct: cum, TooltipLabel: name,
                    TooltipValue: item.Close.ToString("F2", Inv) + " " + quoteUnit));
            }
            rangeText = $"{label} · {daily[start].Date:yyyy-MM-dd} 至 {daily[^1].Date:yyyy-MM-dd} · {daily.Count - start} 个交易日";
        }
        else
        {
            message = _session.IsBusy ? "正在载入金价历史…" : $"暂无{name}历史数据";
        }

        PriceChartPoints = points;
        PriceBaseline = baseline;
        PriceRangeText = rangeText;
        PriceChartMessage = message;
    }

    private static DateTime RangeCutoff(string key, DateTime lastDate) => key switch
    {
        "1m" => lastDate.AddMonths(-1),
        "3m" => lastDate.AddMonths(-3),
        "6m" => lastDate.AddMonths(-6),
        "1y" => lastDate.AddYears(-1),
        "3y" => lastDate.AddYears(-3),
        "5y" => lastDate.AddYears(-5),
        "10y" => lastDate.AddYears(-10),
        _ => DateTime.MinValue,
    };

    // =====================================================================================
    // Block 2: 黄金估值
    // =====================================================================================

    private void RebuildValuation(GoldValuationResult result, GoldInputs inputs)
    {
        var showEffective = result.Indicators.Count(x => Catalog.Any(m => m.Key == x.Key)) < Catalog.Length;
        var rows = new List<GoldValuationIndicatorUi>(Catalog.Length);
        foreach (var meta in Catalog.OrderByDescending(m => BaseWeight(m.Key)))
        {
            var item = result.Find(meta.Key);
            if (item is null)
            {
                rows.Add(new GoldValuationIndicatorUi
                {
                    Key = meta.Key,
                    Name = meta.Name,
                    Role = $"{meta.Direction} · 权重 {BaseWeight(meta.Key) * 100:0}%",
                    ValueText = "—",
                    PercentileText = "样本不足",
                    Note = $"{meta.Source} · 暂无足够历史数据",
                    Hint = meta.Hint,
                    Accent = UiPalette.Flat,
                    HasValue = false,
                });
                continue;
            }
            var weightText = WeightText(item, showEffective);
            rows.Add(new GoldValuationIndicatorUi
            {
                Key = meta.Key,
                Name = meta.Name,
                Role = $"{meta.Direction} · {weightText}",
                ValueText = FormatValue(meta.Key, item.Value),
                PercentileText = $"近{result.WindowYears}年分位 {item.Percentile:0}%",
                HeatText = $"热度 {item.HeatScore:0}°",
                HeatScore = item.HeatScore,
                Note = $"{meta.Source} · 最新 {LatestDateText(meta.Key, item.LatestDate)} · 样本 {item.SampleCount:N0}",
                Hint = meta.Hint,
                Accent = ZoneBrush(GoldValuationAnalytics.ZoneForTemperature(item.HeatScore)),
                HasValue = true,
            });
        }
        ValuationIndicators = rows;
        var available = rows.Count(x => x.HasValue);

        if (result.Temperature is null || available == 0)
        {
            ValuationVerdictText = _session.IsBusy ? "正在计算黄金估值…" : "黄金估值数据不足";
            ValuationDateText = _session.IsBusy ? "" : "暂无可用估值指标";
        }
        else
        {
            var (zoneLabel, _, _, _) = ZoneInfo(GoldValuationAnalytics.ZoneForTemperature(result.Temperature.Value));
            ValuationVerdictText = $"黄金估值综合温度 {result.Temperature.Value.ToString("F1", Inv)}° · {zoneLabel}（{available}/{Catalog.Length} 项指标可用）";
            ValuationDateText = result.AsOfDate == default ? "" : $"估值数据截至 {result.AsOfDate:yyyy-MM-dd}";
        }
        ValuationSourceText =
            "数据来源：美国财政部（10年期实际收益率）· 新浪财经（现货黄金 XAU、沪金主连 AU0、WTI 原油、COMEX 铜 HG）· " +
            "美联储 H.10（名义广义美元指数）· 世界黄金协会 WGC（全球央行季度净购金）· Caldara & Iacoviello（GPR 地缘政治风险）· " +
            "IMF（美国 CPI）· 世界黄金协会 WGC / Metals Focus（全球金矿季度平均 AISC）· SPDR Gold Shares（GLD 月度持仓）· CFTC / Tradingster（COMEX 黄金投机净多头）。" +
            $"十一项权重合计 {GoldValuationAnalytics.AssignedWeightTotal * 100:0}%（无未分配权重），指标卡按权重从高到低排列，综合温度按有效权重加权、缺失项自动归一化；" +
            $"分位按近 {result.WindowYears} 年滚动窗口（历史不足按全部可得数据）计算；点击任意指标卡查看历史曲线。";
    }

    private static string BaseWeightText(string key, double weight) => $"{weight * 100:0}%";

    private static double BaseWeight(string key) => key switch
    {
        GoldIndicatorKeys.RealYield => GoldValuationAnalytics.RealYieldWeight,
        GoldIndicatorKeys.DollarIndex => GoldValuationAnalytics.DollarIndexWeight,
        GoldIndicatorKeys.GoldOilRatio => GoldValuationAnalytics.GoldOilWeight,
        GoldIndicatorKeys.CentralBankBuying => GoldValuationAnalytics.CentralBankWeight,
        GoldIndicatorKeys.GeopoliticalRisk => GoldValuationAnalytics.GeopoliticalRiskWeight,
        GoldIndicatorKeys.GoldCopperRatio => GoldValuationAnalytics.GoldCopperWeight,
        GoldIndicatorKeys.RealGoldPrice => GoldValuationAnalytics.RealGoldPriceWeight,
        GoldIndicatorKeys.GoldAiscRatio => GoldValuationAnalytics.GoldAiscRatioWeight,
        GoldIndicatorKeys.EtfFlow => GoldValuationAnalytics.EtfFlowWeight,
        GoldIndicatorKeys.CftcNetLong => GoldValuationAnalytics.CftcWeight,
        _ => GoldValuationAnalytics.TrendDeviationWeight,
    };

    /// <summary>
    /// Raw weight, plus the renormalised effective weight when at least one indicator is
    /// unavailable (with all eleven weights adding up to 100%, the effective weight only
    /// differs from the raw weight after a missing indicator is dropped).
    /// </summary>
    private static string WeightText(GoldIndicatorResult item, bool showEffective)
    {
        var text = $"权重 {BaseWeightText(item.Key, item.Weight)}";
        if (showEffective && Math.Abs(item.EffectiveWeight - item.Weight / GoldValuationAnalytics.AssignedWeightTotal) > 0.0005)
            text += $"（有效 {item.EffectiveWeight * 100:0}%）";
        return text;
    }

    private static GoldFrequency FrequencyOf(string key) => key switch
    {
        GoldIndicatorKeys.CftcNetLong => GoldFrequency.Weekly,
        GoldIndicatorKeys.CentralBankBuying => GoldFrequency.Quarterly,
        GoldIndicatorKeys.GeopoliticalRisk or GoldIndicatorKeys.RealGoldPrice or GoldIndicatorKeys.EtfFlow
            => GoldFrequency.Monthly,
        _ => GoldFrequency.Daily,
    };

    private static string LatestDateText(string key, DateTime date) =>
        FrequencyOf(key) is GoldFrequency.Monthly or GoldFrequency.Quarterly
            ? date.ToString("yyyy-MM", Inv)
            : date.ToString("yyyy-MM-dd", Inv);

    private static string UnitLabel(string key) => FrequencyOf(key) switch
    {
        GoldFrequency.Weekly => "周",
        GoldFrequency.Monthly => "个月",
        GoldFrequency.Quarterly => "个季度",
        _ => "个交易日",
    };

    private static string FormatValue(string key, double value) => key switch
    {
        GoldIndicatorKeys.RealYield => value.ToString("F2", Inv) + "%",
        GoldIndicatorKeys.DollarIndex => value.ToString("F2", Inv),
        GoldIndicatorKeys.GoldOilRatio => value.ToString("F2", Inv),
        GoldIndicatorKeys.CentralBankBuying => value.ToString("+0.#;-0.#;0", Inv) + " 吨",
        GoldIndicatorKeys.GeopoliticalRisk => value.ToString("F1", Inv),
        GoldIndicatorKeys.GoldCopperRatio => value.ToString("F2", Inv),
        GoldIndicatorKeys.GoldAiscRatio => value.ToString("F2", Inv) + " 倍",
        GoldIndicatorKeys.RealGoldPrice => value.ToString("F2", Inv),
        GoldIndicatorKeys.EtfFlow => value.ToString("+0.0;-0.0;0", Inv) + " 吨",
        GoldIndicatorKeys.CftcNetLong => (value > 0 ? "+" : value < 0 ? "-" : "") + Math.Abs(value).ToString("N0", Inv) + " 手",
        _ => value.ToString("+0.0;-0.0;0.0", Inv) + "%",
    };

    private static string FormatPlain(string key, double value) => key switch
    {
        GoldIndicatorKeys.RealYield => value.ToString("F2", Inv) + "%",
        GoldIndicatorKeys.DollarIndex => value.ToString("F2", Inv),
        GoldIndicatorKeys.GoldOilRatio => value.ToString("F2", Inv),
        GoldIndicatorKeys.CentralBankBuying => value.ToString("+0.##;-0.##;0", Inv) + " 吨",
        GoldIndicatorKeys.GeopoliticalRisk => value.ToString("F1", Inv),
        GoldIndicatorKeys.GoldCopperRatio => value.ToString("F2", Inv),
        GoldIndicatorKeys.GoldAiscRatio => value.ToString("F2", Inv) + " 倍",
        GoldIndicatorKeys.RealGoldPrice => value.ToString("F2", Inv),
        GoldIndicatorKeys.EtfFlow => value.ToString("+0.0#;-0.0#;0", Inv) + " 吨",
        GoldIndicatorKeys.CftcNetLong => (value > 0 ? "+" : value < 0 ? "-" : "") + Math.Abs(value).ToString("N0", Inv) + " 手",
        _ => value.ToString("+0.0#;-0.0#;0", Inv) + "%",
    };

    private static string FrequencyLabel(string key) => FrequencyOf(key) switch
    {
        GoldFrequency.Weekly => "每周",
        GoldFrequency.Monthly => "每月",
        GoldFrequency.Quarterly => "每季度",
        _ => "每日",
    };

    // =====================================================================================
    // Block 3: 金价温度计
    // =====================================================================================

    private void RebuildTemperature(GoldValuationResult result, GoldInputs inputs)
    {
        if (result.Temperature is null || result.Indicators.Count == 0)
        {
            TemperatureScore = double.NaN;
            TemperatureZoneLabel = "数据不足";
            TemperatureZoneBrush = UiPalette.Flat;
            TemperatureScoreText = "--";
            TemperatureVerdictText = _session.IsBusy ? "正在计算金价温度…" : "黄金估值数据不足";
            TemperatureComment = "金价温度由黄金估值的三层十一项指标加权得到；需至少一项指标具备足够历史样本（日频 250 个、周频 52 个、月频 60 个、季频 20 个）。";
            TemperatureComponents = [];
            TemperatureEmptyText = _session.IsBusy
                ? "正在载入黄金价格与宏观估值指标…"
                : "暂无足够的黄金估值数据：需具备宏观定价环境、需求与避险环境、市场估值与交易状态三层十一项指标中至少一项的历史样本。";
            TemperatureBadgeText = _session.IsBusy ? "载入中" : "暂无数据";
            TemperatureSourceLine = GoldSourceLine(result);
            _historyAll = [];
            ApplyTemperatureRange();
            return;
        }

        var score = result.Temperature.Value;
        var (zoneLabel, zoneBrush, verdict, comment) = ZoneInfo(GoldValuationAnalytics.ZoneForTemperature(score));
        TemperatureScore = score;
        TemperatureZoneLabel = zoneLabel;
        TemperatureZoneBrush = zoneBrush;
        TemperatureVerdictText = verdict;
        TemperatureComment = comment;
        TemperatureScoreText = $"{score.ToString("F1", Inv)}°";
        TemperatureEmptyText = "";
        TemperatureBadgeText = _session.IsFromCache ? "缓存 · 黄金估值" : "指标加权 · 实时估值";

        var components = new List<GoldTemperatureComponentUi>(result.Indicators.Count);
        var showEffective = result.Indicators.Count < Catalog.Length;
        // Heaviest weight first (ties keep the catalog order) to mirror the valuation card grid.
        foreach (var item in result.Indicators.OrderByDescending(x => x.Weight))
        {
            var meta = Catalog.FirstOrDefault(x => x.Key == item.Key);
            var heatBrush = ZoneBrush(GoldValuationAnalytics.ZoneForTemperature(item.HeatScore));
            components.Add(new GoldTemperatureComponentUi
            {
                Name = meta?.Name ?? item.Key,
                Role = $"{meta?.Direction ?? (item.Invert ? "越低越热" : "越高越热")} · {WeightText(item, showEffective)}",
                WeightText = WeightText(item, showEffective),
                ValueText = FormatValue(item.Key, item.Value),
                PercentileText = $"近{result.WindowYears}年分位 {item.Percentile:0}%",
                HeatText = $"热度 {item.HeatScore:0}°",
                HeatScore = item.HeatScore,
                ScoreText = $"{item.HeatScore:0}°",
                ContributionText = $"贡献 {item.HeatScore * item.EffectiveWeight:0.0}°",
                Hint = meta?.Hint ?? "",
                Accent = heatBrush,
                BarBrush = heatBrush,
                BarWidth = Math.Max(6, Math.Min(150, item.EffectiveWeight / 25.0 * 150)),
                Available = true,
            });
        }
        TemperatureComponents = components;

        _historyAll = _analysisHistory;
        ApplyTemperatureRange();
        TemperatureSourceLine = GoldSourceLine(result);
    }

    private string GoldSourceLine(GoldValuationResult result)
    {
        var asOf = result.AsOfDate == default ? "" : $"  ·  截至 {result.AsOfDate:yyyy-MM-dd}";
        return "数据来源：美国财政部（10年期实际收益率）· 新浪财经（现货黄金、沪金主连、WTI 原油、COMEX 铜）· " +
               "美联储 H.10（名义广义美元指数）· WGC（全球央行净购金）· Caldara & Iacoviello（GPR）· IMF（美国 CPI）· " +
               $"WGC / Metals Focus（全球金矿平均 AISC）· SPDR Gold Shares（GLD 持仓）· CFTC / Tradingster（黄金投机净多头）{asOf}  ·  " +
               $"十一项权重合计 {GoldValuationAnalytics.AssignedWeightTotal * 100:0}%（无未分配权重），分项按权重从高到低排列；" +
               $"温度按近 {GoldValuationAnalytics.WindowYears} 年滚动分位计算，观察区间只切换历史温度的展示范围；" +
               "曲线位于寒冷刻度线以下的部分以蓝色显示。";
    }

    private void ApplyTemperatureRange()
    {
        var history = _historyAll;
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
        TemperatureHistoryPoints = window
            .Select(p => new ChartPoint(p.Date, p.Score, p.Score, TooltipLabel: "金价温度"))
            .ToList();
        HasThermometerHistory = true;
        var highest = window.MaxBy(p => p.Score)!;
        var lowest = window.MinBy(p => p.Score)!;
        var average = window.Average(p => p.Score);
        TemperatureHistoryRangeText = $"{window[0].Date:yyyy-MM} 至 {window[^1].Date:yyyy-MM}  ·  {window.Count:N0} 个交易日";
        TemperatureHistoryStats = $"区间最高 {highest.Score.ToString("F1", Inv)}°（{highest.Date:yyyy-MM-dd}）  ·  最低 {lowest.Score.ToString("F1", Inv)}°（{lowest.Date:yyyy-MM-dd}）  ·  均值 {average.ToString("F1", Inv)}°";
    }

    // =====================================================================================
    // Valuation detail popup
    // =====================================================================================

    private void RebuildValuationDetail()
    {
        if (_valuationDetailKey is null)
        {
            ValuationDetail = null;
            ValuationDetailPoints = [];
            return;
        }
        var meta = Catalog.FirstOrDefault(x => x.Key == _valuationDetailKey);
        var item = _analysisResult?.Find(_valuationDetailKey);
        if (meta is null || item is null)
        {
            ValuationDetail = null;
            ValuationDetailPoints = [];
            return;
        }

        var range = DetailRangeDefs.FirstOrDefault(r => r.Key == _valuationDetailRangeKey);
        var rangeLabel = range.Label ?? "全部";
        var years = range.Years;
        var series = item.Series;
        var lastDate = series.Count > 0 ? series[^1].Date : DateTime.MinValue;
        var cutoff = years > 0 ? lastDate.AddYears(-years) : DateTime.MinValue;
        var selected = years > 0 ? series.Where(p => p.Date >= cutoff).ToList() : series.ToList();
        if (selected.Count == 0 && series.Count > 0) selected = series.ToList();

        var points = new List<ChartPoint>(selected.Count);
        foreach (var p in selected)
        {
            points.Add(new ChartPoint(p.Date, p.Value, p.Value,
                TooltipLabel: meta.Name,
                TooltipValue: FormatPlain(meta.Key, p.Value)));
        }

        string rangeText = "";
        string statsText = "";
        var unitLabel = UnitLabel(meta.Key);
        if (selected.Count > 0)
        {
            var highest = selected.MaxBy(p => p.Value)!;
            var lowest = selected.MinBy(p => p.Value)!;
            var average = selected.Average(p => p.Value);
            rangeText = $"{rangeLabel} · {selected[0].Date:yyyy-MM} 至 {selected[^1].Date:yyyy-MM}  ·  {selected.Count:N0} {unitLabel}";
            statsText = $"区间最高 {FormatPlain(meta.Key, highest.Value)}（{highest.Date:yyyy-MM-dd}）  ·  最低 {FormatPlain(meta.Key, lowest.Value)}（{lowest.Date:yyyy-MM-dd}）  ·  均值 {FormatPlain(meta.Key, average)}";
        }

        var arrow = item.Invert
            ? "反向计分（值越高温度越低：热度 = 100 − 分位）"
            : "正向计分（值越高温度越高：热度 = 分位）";
        var windowStats =
            $"近 {GoldValuationAnalytics.WindowYears} 年窗口（{item.WindowStart:yyyy-MM-dd} 起）：最低 {FormatPlain(meta.Key, item.WindowMin)}  ·  " +
            $"中位 {FormatPlain(meta.Key, item.WindowMedian)}  ·  最高 {FormatPlain(meta.Key, item.WindowMax)}  ·  样本 {item.SampleCount:N0} {unitLabel}";

        ValuationDetailPoints = points;
        ValuationDetail = new GoldValuationDetailUi
        {
            Key = meta.Key,
            Name = meta.Name,
            Role = $"{meta.Kind} · {arrow}",
            ValueText = FormatValue(meta.Key, item.Value),
            PercentileText = $"近{GoldValuationAnalytics.WindowYears}年分位 {item.Percentile:0}%",
            HeatText = $"热度 {item.HeatScore:0}°",
            LatestText = $"最新观测 {LatestDateText(meta.Key, item.LatestDate)}",
            WindowText = windowStats,
            WindowStatsText = windowStats,
            RangeText = rangeText,
            StatsText = statsText,
            Points = points,
            Accent = ZoneBrush(GoldValuationAnalytics.ZoneForTemperature(item.HeatScore)),
            Footnote =
                $"指标口径：{meta.Source}。{meta.Hint}。分位与热度固定按近 {GoldValuationAnalytics.WindowYears} 年滚动窗口计算（{FrequencyLabel(meta.Key)}更新，样本不足时按全部可得数据），不随观察区间变化；" +
                $"观察区间只切换下方历史曲线的展示范围。热度 {item.HeatScore:0}° × 有效权重 {item.EffectiveWeight * 100:0}% = 对综合温度的贡献 {item.HeatScore * item.EffectiveWeight:0.0}°。",
        };
    }

    // =====================================================================================
    // Shared zone styling
    // =====================================================================================

    private static Brush ZoneBrush(ValuationZone zone) => zone switch
    {
        ValuationZone.Frozen => ZoneFrozen,
        ValuationZone.Cool => ZoneCool,
        ValuationZone.Neutral => ZoneNeutral,
        ValuationZone.Warm => ZoneWarm,
        _ => ZoneHot,
    };

    private static (string Label, Brush Brush, string Verdict, string Comment) ZoneInfo(ValuationZone zone) => zone switch
    {
        ValuationZone.Frozen => ("冰点 · 低估", ZoneFrozen, "金价冰点 · 估值低估",
            "金价温度处于冰点：估值与交易指标整体偏冷，同时全球央行购金与地缘避险需求提供较强支撑，黄金相对便宜，可作为长期配置的观察窗口；需结合利率与美元走势确认拐点。"),
        ValuationZone.Cool => ("偏冷 · 低估", ZoneCool, "金价偏冷 · 估值偏低",
            "金价温度偏冷：估值与交易拥挤度处于历史偏低区间，且央行购金、地缘风险等需求端指标提供支撑，黄金配置性价比相对提升。"),
        ValuationZone.Neutral => ("中性", ZoneNeutral, "金价中性 · 估值均衡",
            "金价温度处于历史中枢附近：宏观定价、需求避险与估值交易三类信号多空均衡，黄金定价大致合理，适合均衡配置或定投。"),
        ValuationZone.Warm => ("偏热 · 高估", ZoneWarm, "金价偏热 · 估值偏高",
            "金价温度偏热：实际价格、金价 / 开采成本比、趋势偏离、ETF 流入或投机仓位等估值交易指标整体走高，黄金估值处于历史偏高区间，追高的性价比下降。"),
        _ => ("过热 · 高估", ZoneHot, "金价过热 · 估值高估",
            "金价温度过热：估值与交易拥挤度共振走高，黄金相对开采成本与历史实际价格偏贵、仓位拥挤；一旦实际利率反弹或避险降温，回调风险较大。"),
    };
}
