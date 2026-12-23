using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Services;
using BondWeather.App.Ui;

namespace BondWeather.App.ViewModels;

/// <summary>One 黄金估值 indicator row (latest value + percentile); filled once the model is wired in.</summary>
public sealed class GoldValuationIndicatorUi
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string Note { get; init; }
    public bool HasValue { get; init; }
}

/// <summary>One weighted component of the 金价温度计 (name / weight / score / contribution).</summary>
public sealed class GoldTemperatureComponentUi
{
    public required string Name { get; init; }
    public required string WeightText { get; init; }
    public required string ScoreText { get; init; }
    public required string ContributionText { get; init; }
    public required Brush BarBrush { get; init; }
    public double BarWidth { get; init; }
    public bool Available { get; init; }
}

/// <summary>
/// 黄金 page framework. Three blocks matching the 红利 layout:
/// (1) 金价走势 — default 分时, switchable to historical gold price ranges;
/// (2) 黄金估值 — systematic valuation indicators and algorithms (to be wired in);
/// (3) 金价温度计 — weighted 0–100° gold temperature with a custom cold threshold.
/// The data sources, indicators and weights are intentionally left as placeholders
/// for the next iteration.
/// </summary>
public sealed class GoldViewModel : PageViewModelBase
{
    private const string IntradayKey = "intraday";

    private static readonly (string Key, string Label)[] PriceRangeDefs =
    [
        (IntradayKey, "分时"),
        ("1m", "近1月"), ("3m", "近3月"), ("6m", "近6月"),
        ("1y", "近1年"), ("3y", "近3年"), ("5y", "近5年"), ("10y", "近10年"), ("all", "全部"),
    ];

    private readonly GoldSession _session;
    private readonly AppSettings _settings;
    private bool _hasLoadedOnce;

    private string _priceRangeKey = IntradayKey;
    private IReadOnlyList<ChartPoint> _priceChartPoints = [];
    private string _priceText = "--";
    private string _priceChangeText = "--";
    private Brush _priceChangeBrush = UiPalette.Flat;
    private string _priceUpdatedText = "行情待接入";
    private string _priceRangeText = "分时 · 等待数据";
    private string _priceChartMessage = "金价分时数据待接入";
    private string _priceSourceText = "数据源待接入";
    private string _badgeText = "框架 · 待接入";
    private string _snapshotLine = "金价快照  --";
    private string _fetchedLine = "本机快照  --";

    private IReadOnlyList<GoldValuationIndicatorUi> _valuationIndicators = [];
    private string _valuationVerdictText = "黄金估值模型待接入";
    private string _valuationNote =
        "将用一组黄金专属指标与算法对金价做系统估值：每个指标展示最新值、历史分位与走势曲线，" +
        "并汇总为综合估值结论（高估 / 合理 / 低估）。指标与算法待接入。";

    private double _temperatureScore = double.NaN;
    private string _temperatureZoneLabel = "数据不足";
    private Brush _temperatureZoneBrush = UiPalette.Flat;
    private string _temperatureScoreText = "--";
    private string _temperatureVerdictText = "等待黄金估值指标接入";
    private string _temperatureComment = "金价温度由黄金估值指标加权得到；指标与权重确认后将在此显示 0–100° 的温度。";
    private IReadOnlyList<GoldTemperatureComponentUi> _temperatureComponents = [];
    private string _temperatureEmptyText =
        "分项指标与权重待接入：将按「指标权重 × 指标热度」加权合成金价温度，并给出高估 / 低估判断；" +
        "仪表盘与历史曲线支持自定义寒冷刻度线，刻度线以下以蓝色显示。";
    private double _coldThreshold;

    public GoldViewModel(GoldSession session, AppSettings settings)
    {
        _session = session;
        _settings = settings;
        _coldThreshold = Math.Clamp(Math.Round(settings.GoldThermometerColdThreshold), 0, 100);
        Eyebrow = "GOLD  ·  黄金";
        Title = "黄金";
        Subtitle = "金价走势 · 黄金估值 · 金价温度计";
        foreach (var (key, label) in PriceRangeDefs)
            PriceRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncPriceRangeOptions();
        SelectPriceRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || PriceRangeDefs.All(x => x.Key != key)) return;
            _priceRangeKey = key;
            SyncPriceRangeOptions();
            RebuildPriceChart();
        });
    }

    public ObservableCollection<OptionUi> PriceRangeOptions { get; } = [];
    public ICommand SelectPriceRangeCommand { get; }

    // ---- Block 1: 金价走势 ----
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
    public string PriceText { get => _priceText; private set => SetProperty(ref _priceText, value); }
    public string PriceChangeText { get => _priceChangeText; private set => SetProperty(ref _priceChangeText, value); }
    public Brush PriceChangeBrush { get => _priceChangeBrush; private set => SetProperty(ref _priceChangeBrush, value); }
    public string PriceUpdatedText { get => _priceUpdatedText; private set => SetProperty(ref _priceUpdatedText, value); }
    public string PriceRangeText { get => _priceRangeText; private set => SetProperty(ref _priceRangeText, value); }
    public string PriceChartMessage { get => _priceChartMessage; private set => SetProperty(ref _priceChartMessage, value); }
    public string PriceSourceText { get => _priceSourceText; private set => SetProperty(ref _priceSourceText, value); }
    public string BadgeText { get => _badgeText; private set => SetProperty(ref _badgeText, value); }
    public string SnapshotLine { get => _snapshotLine; private set => SetProperty(ref _snapshotLine, value); }
    public string FetchedLine { get => _fetchedLine; private set => SetProperty(ref _fetchedLine, value); }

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
    public bool HasValuation => _valuationIndicators.Count > 0;
    public string ValuationVerdictText { get => _valuationVerdictText; private set => SetProperty(ref _valuationVerdictText, value); }
    public string ValuationNote { get => _valuationNote; private set => SetProperty(ref _valuationNote, value); }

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

    public Task EnsureLoadedAsync() => _hasLoadedOnce ? Task.CompletedTask : RefreshAsync();

    public Task AutoRefreshAsync() => _session.RefreshRealtimeAsync();

    public override async Task RefreshAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await _session.RefreshAllAsync();
            _hasLoadedOnce = true;
            RebuildAll();
        }
        catch (Exception ex)
        {
            Error = ErrorText(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SyncPriceRangeOptions()
    {
        foreach (var option in PriceRangeOptions) option.IsSelected = option.Key == _priceRangeKey;
    }

    private void RebuildAll()
    {
        BadgeText = "框架 · 待接入";
        Error = null;
        Notice = null;
        RebuildPriceChart();
    }

    /// <summary>
    /// Rebuild the 金价走势 block for the selected range. The gold price series is
    /// not wired in yet, so the block stays in its explicit empty state.
    /// </summary>
    private void RebuildPriceChart()
    {
        var label = PriceRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label ?? "分时";
        PriceChartPoints = [];
        PriceRangeText = $"{label} · 等待数据";
        PriceChartMessage = _priceRangeKey == IntradayKey ? "金价分时数据待接入" : $"金价{label}历史数据待接入";
    }
}
