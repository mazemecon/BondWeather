using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Services;
using BondWeather.App.Ui;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

public sealed class ThermometerComponentUi
{
    public required string Name { get; init; }
    public required string Role { get; init; }
    public required string ValueText { get; init; }
    public required string PercentileText { get; init; }
    public required string HeatText { get; init; }
    public required double HeatScore { get; init; }
    public required string ContributionText { get; init; }
    public required string Hint { get; init; }
    public required Brush Accent { get; init; }
}

/// <summary>
/// Valuation page: 债市温度计 (bond market temperature) and 股债性价比
/// (equity-bond risk premium). All numbers come from
/// <see cref="ValuationAnalytics"/>; this class only formats them.
/// </summary>
public sealed class ValuationViewModel : PageViewModelBase
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Brush ZoneFrozen = UiPalette.Freeze("#3E78A0");
    private static readonly Brush ZoneCool = UiPalette.Freeze("#4E8F9E");
    private static readonly Brush ZoneNeutral = UiPalette.Freeze("#B08A3E");
    private static readonly Brush ZoneWarm = UiPalette.Freeze("#D4843F");
    private static readonly Brush ZoneHot = UiPalette.Freeze("#C9503E");
    private static readonly Brush SpreadChartAccent = UiPalette.Freeze("#C08A45");

    private readonly ValuationSession _session;
    private readonly AppSettings _settings;
    private string _windowKey = "10y";
    private string _thermometerRangeKey = "10y";
    private double _coldThreshold = 40;
    private IReadOnlyList<ThermometerHistoryPoint> _thermometerHistoryAll = [];
    private double _thermometerScore = double.NaN;
    private string _thermometerZoneLabel = "等待数据";
    private Brush _thermometerZoneBrush = UiPalette.Muted;
    private string _thermometerComment = "";
    private string _thermometerVerdict = "";
    private string _thermometerScoreText = "--";
    private string _thermometerSourceLine = "正在载入中债估值曲线…";
    private string _thermometerBadgeText = "等待数据";
    private string _thermometerEmptyText = "";
    private bool _hasThermometer;
    private IReadOnlyList<ThermometerComponentUi> _thermometerComponents = [];
    private IReadOnlyList<ChartPoint> _thermometerHistoryPoints = [];
    private string _thermometerHistoryRangeText = "";
    private string _thermometerHistoryStats = "";
    private bool _hasThermometerHistory;
    private string _windowLabel = "近10年";
    private string _spreadText = "--";
    private Brush _spreadBrush = UiPalette.Muted;
    private string _spreadPercentileText = "--";
    private string _spreadZoneLabel = "等待数据";
    private string _spreadComment = "";
    private string _spreadRangeText = "";
    private string _peText = "--";
    private string _earningsYieldText = "--";
    private string _bondYieldText = "--";
    private string _ratioText = "--";
    private string _equitySourceLine = "正在载入沪深300估值与10年国债收益率…";
    private string _equityBadgeText = "等待数据";
    private string _equityEmptyText = "";
    private bool _hasEquityBond;
    private IReadOnlyList<ChartPoint> _spreadChartPoints = [];

    public ValuationViewModel(ValuationSession session, AppSettings settings)
    {
        _session = session;
        _settings = settings;
        _coldThreshold = Math.Clamp(Math.Round(settings.BondThermometerColdThreshold), 0, 100);
        Eyebrow = "VALUATION  ·  债券估值";
        Title = "债券估值";
        Subtitle = "债市温度计衡量债券自身贵贱，股债性价比比较股票与债券的相对吸引力；两者都基于公开历史数据的历史分位。";
        foreach (var (key, label) in new[] { ("5y", "近5年"), ("10y", "近10年"), ("all", "全部") })
            WindowOptions.Add(new OptionUi { Key = key, Label = label });
        SyncWindowOptions();
        foreach (var (key, label) in new[] { ("5y", "近5年"), ("10y", "近10年"), ("all", "全部") })
            ThermometerRangeOptions.Add(new OptionUi { Key = key, Label = label });
        SyncThermometerRangeOptions();
        SelectThermometerRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _thermometerRangeKey) return;
            if (ThermometerRangeOptions.All(o => o.Key != key)) return;
            _thermometerRangeKey = key;
            SyncThermometerRangeOptions();
            ApplyThermometerRange();
        });
        SelectWindowCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _windowKey) return;
            if (WindowOptions.All(o => o.Key != key)) return;
            _windowKey = key;
            SyncWindowOptions();
            RebuildEquityBond();
        });
        RefreshCommand = new AsyncRelayCommand(() => _session.RefreshAllAsync());
        _session.Changed += (_, _) => OnSessionChanged();
        OnSessionChanged();
    }

    public ObservableCollection<OptionUi> WindowOptions { get; } = [];
    public ICommand SelectWindowCommand { get; }

    // ---- Observation range of the bond thermometer history chart ----
    public ObservableCollection<OptionUi> ThermometerRangeOptions { get; } = [];
    public ICommand SelectThermometerRangeCommand { get; }

    /// <summary>User-defined cold threshold (0-100°): below it the gauge arc and history curve are blue.</summary>
    public double ColdThreshold
    {
        get => _coldThreshold;
        set
        {
            var clamped = Math.Clamp(Math.Round(value), 0, 100);
            if (!SetProperty(ref _coldThreshold, clamped)) return;
            Raise(nameof(ColdThresholdText));
            _settings.BondThermometerColdThreshold = clamped;
            _settings.Save();
        }
    }

    public string ColdThresholdText => $"{_coldThreshold:0}°";

    // ---- 债市温度计 ----
    public bool HasThermometer { get => _hasThermometer; private set => SetProperty(ref _hasThermometer, value); }
    public double ThermometerScore { get => _thermometerScore; private set => SetProperty(ref _thermometerScore, value); }
    public string ThermometerZoneLabel { get => _thermometerZoneLabel; private set => SetProperty(ref _thermometerZoneLabel, value); }
    public Brush ThermometerZoneBrush { get => _thermometerZoneBrush; private set => SetProperty(ref _thermometerZoneBrush, value); }
    public string ThermometerComment { get => _thermometerComment; private set => SetProperty(ref _thermometerComment, value); }
    public string ThermometerVerdictText { get => _thermometerVerdict; private set => SetProperty(ref _thermometerVerdict, value); }
    public string ThermometerScoreText { get => _thermometerScoreText; private set => SetProperty(ref _thermometerScoreText, value); }
    public string ThermometerSourceLine { get => _thermometerSourceLine; private set => SetProperty(ref _thermometerSourceLine, value); }
    public string ThermometerBadgeText { get => _thermometerBadgeText; private set => SetProperty(ref _thermometerBadgeText, value); }
    public string ThermometerEmptyText { get => _thermometerEmptyText; private set => SetProperty(ref _thermometerEmptyText, value); }
    public IReadOnlyList<ThermometerComponentUi> ThermometerComponents { get => _thermometerComponents; private set => SetProperty(ref _thermometerComponents, value); }
    public IReadOnlyList<ChartPoint> ThermometerHistoryPoints { get => _thermometerHistoryPoints; private set => SetProperty(ref _thermometerHistoryPoints, value); }
    public string ThermometerHistoryRangeText { get => _thermometerHistoryRangeText; private set => SetProperty(ref _thermometerHistoryRangeText, value); }
    public string ThermometerHistoryStats { get => _thermometerHistoryStats; private set => SetProperty(ref _thermometerHistoryStats, value); }
    public bool HasThermometerHistory { get => _hasThermometerHistory; private set => SetProperty(ref _hasThermometerHistory, value); }

    // ---- 股债性价比 ----
    public bool HasEquityBond { get => _hasEquityBond; private set => SetProperty(ref _hasEquityBond, value); }
    public string WindowLabel { get => _windowLabel; private set => SetProperty(ref _windowLabel, value); }
    public string SpreadText { get => _spreadText; private set => SetProperty(ref _spreadText, value); }
    public Brush SpreadBrush { get => _spreadBrush; private set => SetProperty(ref _spreadBrush, value); }
    public string SpreadPercentileText { get => _spreadPercentileText; private set => SetProperty(ref _spreadPercentileText, value); }
    public string SpreadZoneLabel { get => _spreadZoneLabel; private set => SetProperty(ref _spreadZoneLabel, value); }
    public string SpreadComment { get => _spreadComment; private set => SetProperty(ref _spreadComment, value); }
    public string SpreadRangeText { get => _spreadRangeText; private set => SetProperty(ref _spreadRangeText, value); }
    public string PeText { get => _peText; private set => SetProperty(ref _peText, value); }
    public string EarningsYieldText { get => _earningsYieldText; private set => SetProperty(ref _earningsYieldText, value); }
    public string BondYieldText { get => _bondYieldText; private set => SetProperty(ref _bondYieldText, value); }
    public string RatioText { get => _ratioText; private set => SetProperty(ref _ratioText, value); }
    public string EquitySourceLine { get => _equitySourceLine; private set => SetProperty(ref _equitySourceLine, value); }
    public string EquityBadgeText { get => _equityBadgeText; private set => SetProperty(ref _equityBadgeText, value); }
    public string EquityEmptyText { get => _equityEmptyText; private set => SetProperty(ref _equityEmptyText, value); }
    public IReadOnlyList<ChartPoint> SpreadChartPoints { get => _spreadChartPoints; private set => SetProperty(ref _spreadChartPoints, value); }
    public Brush ChartAccent => SpreadChartAccent;

    public override Task RefreshAsync() => _session.RefreshAllAsync();

    private void SyncWindowOptions()
    {
        foreach (var option in WindowOptions) option.IsSelected = option.Key == _windowKey;
    }

    private void SyncThermometerRangeOptions()
    {
        foreach (var option in ThermometerRangeOptions) option.IsSelected = option.Key == _thermometerRangeKey;
    }

    private void OnSessionChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        Notice = _session.Notice;
        RebuildThermometer();
        RebuildEquityBond();
    }

    private void RebuildThermometer()
    {
        var inputs = _session.Inputs;
        var series = (inputs.Treasury10Y, inputs.Treasury1Y, inputs.Treasury5Y, inputs.AaaMtn5Y);
        var result = ValuationAnalytics.AnalyzeThermometer(
            series.Treasury10Y, series.Treasury1Y, series.Treasury5Y, series.AaaMtn5Y, inputs.Csi300);
        if (!result.HasScore)
        {
            HasThermometer = false;
            ThermometerScore = double.NaN;
            ThermometerZoneLabel = "等待数据";
            ThermometerZoneBrush = UiPalette.Muted;
            ThermometerComment = "";
            ThermometerVerdictText = "";
            ThermometerScoreText = "--";
            ThermometerComponents = [];
            _thermometerHistoryAll = [];
            ThermometerHistoryPoints = [];
            ThermometerHistoryRangeText = "";
            ThermometerHistoryStats = "";
            HasThermometerHistory = false;
            ThermometerBadgeText = _session.IsBusy ? "载入中" : "暂无数据";
            ThermometerEmptyText = _session.IsBusy
                ? "正在载入中债估值曲线与沪深300估值…"
                : "暂无足够的估值历史（10年国债、1年国债、5年国债、5年AAA中短票与沪深300市盈率）。";
            ThermometerSourceLine = "数据来源：中债金融估值中心收益率曲线  ·  中证指数有限公司";
            return;
        }

        var score = result.Score!.Value;
        var (zoneLabel, zoneBrush, verdict, comment) = ThermometerZoneInfo(ValuationAnalytics.ZoneForTemperature(score));
        HasThermometer = true;
        ThermometerScore = score;
        ThermometerZoneLabel = zoneLabel;
        ThermometerZoneBrush = zoneBrush;
        ThermometerVerdictText = verdict;
        ThermometerScoreText = $"{score:F1}°";
        ThermometerComment = comment;
        ThermometerComponents = result.Components.Select(BuildComponentUi).ToList();
        ThermometerBadgeText = _session.IsFromCache ? "缓存 · 中债曲线" : "中债估值曲线";
        ThermometerEmptyText = "";
        RebuildThermometerHistory(inputs);
        ThermometerSourceLine = $"数据来源：中债金融估值中心收益率曲线（10年/1年/5年国债、5年AAA中短票）  ·  中证指数有限公司（沪深300市盈率）  ·  温度按近{ValuationAnalytics.ThermometerWindowYears}年滚动分位计算，观察区间只切换历史温度的展示范围  ·  截至 {result.AsOfDate:yyyy-MM-dd}";
    }

    private void RebuildThermometerHistory(ValuationInputs inputs)
    {
        _thermometerHistoryAll = ValuationAnalytics.AnalyzeThermometerHistory(
            inputs.Treasury10Y, inputs.Treasury1Y, inputs.Treasury5Y, inputs.AaaMtn5Y, inputs.Csi300);
        ApplyThermometerRange();
    }

    private void ApplyThermometerRange()
    {
        var history = _thermometerHistoryAll;
        if (history.Count < 2)
        {
            ThermometerHistoryPoints = [];
            ThermometerHistoryRangeText = "";
            ThermometerHistoryStats = "";
            HasThermometerHistory = false;
            return;
        }
        var years = _thermometerRangeKey switch { "5y" => 5, "10y" => 10, _ => 0 };
        var cutoff = years > 0 ? history[^1].Date.AddYears(-years) : DateTime.MinValue;
        var window = years > 0 ? history.Where(p => p.Date >= cutoff).ToList() : history.ToList();
        if (window.Count < 2) window = history.ToList();
        ThermometerHistoryPoints = window
            .Select(p => new ChartPoint(p.Date, p.Score, p.Score))
            .ToList();
        HasThermometerHistory = true;
        var highest = window.MaxBy(p => p.Score)!;
        var lowest = window.MinBy(p => p.Score)!;
        var average = window.Average(p => p.Score);
        ThermometerHistoryRangeText = $"{window[0].Date:yyyy-MM} 至 {window[^1].Date:yyyy-MM}  ·  {window.Count:N0} 个交易日";
        ThermometerHistoryStats = $"区间最高 {highest.Score:F1}°（{highest.Date:yyyy-MM-dd}）  ·  最低 {lowest.Score:F1}°（{lowest.Date:yyyy-MM-dd}）  ·  均值 {average:F1}°";
    }

    private void RebuildEquityBond()
    {
        var inputs = _session.Inputs;
        var years = WindowYears(_windowKey);
        var report = ValuationAnalytics.AnalyzeEquityBond(inputs.Csi300, inputs.Treasury10Y, years);
        WindowLabel = _windowKey switch { "5y" => "近5年", "all" => "全部历史", _ => "近10年" };
        if (!report.HasData)
        {
            HasEquityBond = false;
            SpreadText = "--";
            SpreadBrush = UiPalette.Muted;
            SpreadPercentileText = "--";
            SpreadZoneLabel = "等待数据";
            SpreadComment = "";
            SpreadRangeText = "";
            PeText = "--";
            EarningsYieldText = "--";
            BondYieldText = "--";
            RatioText = "--";
            SpreadChartPoints = [];
            EquityBadgeText = _session.IsBusy ? "载入中" : "暂无数据";
            EquityEmptyText = _session.IsBusy
                ? "正在载入沪深300估值与10年国债收益率…"
                : "暂无足够的沪深300市盈率与10年国债收益率数据。";
            EquitySourceLine = "数据来源：中证指数有限公司  ·  中债金融估值中心";
            return;
        }

        HasEquityBond = true;
        PeText = report.Pe.ToString("F2", Inv);
        EarningsYieldText = report.EarningsYieldPct.ToString("F2", Inv) + "%";
        BondYieldText = report.BondYieldPct.ToString("F3", Inv) + "%";
        SpreadText = report.SpreadPct.ToString("F2", Inv) + "%";
        RatioText = report.Ratio.ToString("F2", Inv);
        EquityEmptyText = "";
        EquityBadgeText = _session.IsFromCache ? "缓存 · 估值数据" : "最新估值数据";

        if (report.SpreadPercentile is null)
        {
            SpreadBrush = UiPalette.Muted;
            SpreadPercentileText = "样本不足，暂不计算分位";
            SpreadZoneLabel = "样本不足";
            SpreadComment = "所选区间内的有效交易日不足 60 个，暂无法给出稳定的历史分位判断。";
        }
        else
        {
            var (zoneLabel, zoneBrush, comment) = EquityBondZoneInfo(
                ValuationAnalytics.ZoneForEquityBond(report.SpreadPercentile.Value));
            SpreadBrush = zoneBrush;
            SpreadPercentileText = $"{WindowLabel}分位 {report.SpreadPercentile.Value:0}%";
            SpreadZoneLabel = zoneLabel;
            SpreadComment = comment;
        }
        SpreadRangeText = report.WindowMinSpread is null
            ? ""
            : $"区间最低 {report.WindowMinSpread.Value:F2}%  ·  中位 {report.WindowMedianSpread!.Value:F2}%  ·  最高 {report.WindowMaxSpread!.Value:F2}%  ·  {report.WindowSampleCount:N0} 个交易日";

        var chartStart = years > 0 ? report.AsOfDate.AddYears(-years) : DateTime.MinValue;
        SpreadChartPoints = report.Points
            .Where(p => p.Date >= chartStart)
            .Select(p => new ChartPoint(p.Date, p.SpreadPct, p.Pe, p.BondYieldPct, p.Ratio))
            .ToList();
        EquitySourceLine = $"数据来源：中证指数有限公司（沪深300日度市盈率）  ·  中债金融估值中心（10年期国债收益率）  ·  截至 {report.AsOfDate:yyyy-MM-dd}";
    }

    private ThermometerComponentUi BuildComponentUi(BondThermometerComponent component)
    {
        var (name, kind, hint, unit) = component.Key switch
        {
            ValuationKeys.YieldLevel => ("10年期国债收益率", "利率水平", "收益率越低 → 债券越贵 → 温度越高", "%"),
            ValuationKeys.TermSpread => ("期限利差（10年 − 1年）", "曲线形态", "利差越窄 → 长端越贵 → 温度越高", "%"),
            ValuationKeys.CreditSpread => ("信用利差（5年AAA中短票 − 5年国债）", "信用溢价", "利差越窄 → 信用债越贵 → 温度越高", "%"),
            _ => ("股债比价（沪深300盈利收益率 ÷ 10年国债）", "跨资产", "比价越高 → 股票相对债券越便宜 → 债券越贵 → 温度越高", " 倍"),
        };
        var brush = ThermometerZoneInfo(ValuationAnalytics.ZoneForTemperature(component.HeatScore)).Brush;
        return new ThermometerComponentUi
        {
            Name = name,
            Role = $"{kind}  ·  权重 {component.EffectiveWeight * 100:0}%",
            ValueText = (unit == " 倍" ? component.Value.ToString("F2", Inv) : component.Value.ToString("F3", Inv)) + unit,
            PercentileText = $"近{ValuationAnalytics.ThermometerWindowYears}年分位 {component.Percentile:0}%",
            HeatText = $"热度 {component.HeatScore:0}",
            HeatScore = component.HeatScore,
            ContributionText = $"贡献 {component.HeatScore * component.EffectiveWeight:0.0}°",
            Hint = hint,
            Accent = brush,
        };
    }

    private static int WindowYears(string key) => key switch
    {
        "5y" => 5,
        "all" => 0,
        _ => ValuationAnalytics.DefaultEquityBondWindowYears,
    };

    private static (string Label, Brush Brush, string Verdict, string Comment) ThermometerZoneInfo(ValuationZone zone) => zone switch
    {
        ValuationZone.Frozen => ("冰点 · 低估", ZoneFrozen, "债市冰点 · 估值低估",
            "债市温度处于冰点：收益率处于近5年高位、利差偏阔、股债比价偏低，债券估值便宜，配置价值较高；需结合基本面确认利率是否仍有上行压力。"),
        ValuationZone.Cool => ("偏冷 · 偏低", ZoneCool, "债市偏冷 · 估值偏低",
            "债市温度偏冷：收益率与利差整体处于近5年偏高位置，债券估值偏低，仍具一定配置价值。"),
        ValuationZone.Neutral => ("中性", ZoneNeutral, "债市中性 · 估值均衡",
            "债市温度处于历史中枢附近：收益率、利差与股债比价定价相对均衡，多空信号不明显，适合均衡配置。"),
        ValuationZone.Warm => ("偏热 · 偏高", ZoneWarm, "债市偏热 · 估值偏高",
            "债市温度偏热：收益率处于近5年偏低位置、利差偏窄或股债比价偏高，债市估值偏高，追高的性价比下降，需关注久期风险。"),
        _ => ("过热 · 高估", ZoneHot, "债市过热 · 估值高估",
            "债市温度过热：收益率处于近5年低位、利差压缩，债市估值偏贵；一旦利率反弹，长久期债券回撤风险较大。"),
    };

    private static (string Label, Brush Brush, string Comment) EquityBondZoneInfo(EquityBondZone zone) => zone switch
    {
        EquityBondZone.EquityAttractive => ("股票性价比高", ZoneHot,
            "股债利差处于区间高位：沪深300盈利收益率相对10年国债明显更有吸引力，股票类资产性价比突出，债券相对偏贵。"),
        EquityBondZone.EquityLean => ("股票性价比偏高", ZoneWarm,
            "股债利差高于区间中枢：股票相对债券的吸引力偏强。"),
        EquityBondZone.Balanced => ("股债均衡", UiPalette.Muted,
            "股债利差处于区间中枢附近：股票与债券的相对性价比大致均衡。"),
        EquityBondZone.BondLean => ("债券性价比偏高", UiPalette.Accent,
            "股债利差低于区间中枢：债券相对股票的吸引力偏强。"),
        _ => ("债券性价比高", ZoneFrozen,
            "股债利差处于区间低位：债券收益率相对股票盈利收益率更有吸引力，债券配置价值突出，股票相对债券偏贵。"),
    };
}
