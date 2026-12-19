using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Services;
using BondWeather.App.Ui;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

/// <summary>
/// Three official-index cards embedded in the market page (one-year index level
/// only) plus the enlarged detail popup. There is no standalone history page and
/// no daily history table.
/// </summary>
public sealed class HistoryViewModel : PageViewModelBase
{
    private readonly HistorySession _session;
    private IReadOnlyList<IndexCardUi> _cards = [];
    private string _indexNote = "";
    private bool _isDetailOpen;
    private string _detailBenchmarkId = "";
    private string _detailTitle = "";
    private string _detailBadgeText = "官方财富指数";
    private string _detailSourceLine = "";
    private string _detailRange = "1y";
    private string _detailRangeText = "";
    private string _detailPeriodReturnText = "--";
    private Brush _detailPeriodReturnBrush = UiPalette.Muted;
    private string _detailLatestDailyText = "--";
    private Brush _detailLatestDailyBrush = UiPalette.Muted;
    private string _detailLatestEggsText = "--";
    private string _detailHighText = "--";
    private string _detailLowText = "--";
    private string _detailUpDaysText = "--";
    private IReadOnlyList<ChartPoint> _detailChartPoints = [];
    private Brush _detailChartAccent = UiPalette.Accent;

    public HistoryViewModel(HistorySession session)
    {
        _session = session;
        foreach (var pair in new[] { ("1m", "近1月"), ("3m", "近3月"), ("6m", "近6月"), ("1y", "近1年"), ("3y", "近3年"), ("all", "全部") })
            DetailRangeOptions.Add(new OptionUi { Key = pair.Item1, Label = pair.Item2 });
        SyncRangeOptions();
        OpenDetailCommand = new RelayCommand(p =>
        {
            if (p is string id) OpenDetail(id);
        });
        CloseDetailCommand = new RelayCommand(CloseDetail);
        SelectDetailRangeCommand = new RelayCommand(p =>
        {
            if (p is not string key || key == _detailRange) return;
            _detailRange = key;
            SyncRangeOptions();
            RebuildDetail();
        });
        RefreshCommand = new AsyncRelayCommand(() => _session.RefreshAllAsync());
        _indexNote = string.Join("  ", Benchmarks.All.Select(b => $"{b.Name}：{b.Description}")) +
                     " 三者均为中债官方财富指数（含票息再投资），仅显示近一年指数走势；历史表现不代表未来收益。";
        _session.Changed += (_, _) => OnHistoryChanged();
        OnHistoryChanged();
    }

    public ObservableCollection<OptionUi> DetailRangeOptions { get; } = [];
    public ICommand OpenDetailCommand { get; }
    public ICommand CloseDetailCommand { get; }
    public ICommand SelectDetailRangeCommand { get; }

    public IReadOnlyList<IndexCardUi> Cards { get => _cards; private set => SetProperty(ref _cards, value); }
    public string IndexNote { get => _indexNote; private set => SetProperty(ref _indexNote, value); }
    public bool IsDetailOpen { get => _isDetailOpen; private set => SetProperty(ref _isDetailOpen, value); }
    public string DetailTitle { get => _detailTitle; private set => SetProperty(ref _detailTitle, value); }
    public string DetailBadgeText { get => _detailBadgeText; private set => SetProperty(ref _detailBadgeText, value); }
    public string DetailSourceLine { get => _detailSourceLine; private set => SetProperty(ref _detailSourceLine, value); }
    public string DetailRangeText { get => _detailRangeText; private set => SetProperty(ref _detailRangeText, value); }
    public string DetailPeriodReturnText { get => _detailPeriodReturnText; private set => SetProperty(ref _detailPeriodReturnText, value); }
    public Brush DetailPeriodReturnBrush { get => _detailPeriodReturnBrush; private set => SetProperty(ref _detailPeriodReturnBrush, value); }
    public string DetailLatestDailyText { get => _detailLatestDailyText; private set => SetProperty(ref _detailLatestDailyText, value); }
    public Brush DetailLatestDailyBrush { get => _detailLatestDailyBrush; private set => SetProperty(ref _detailLatestDailyBrush, value); }
    public string DetailLatestEggsText { get => _detailLatestEggsText; private set => SetProperty(ref _detailLatestEggsText, value); }
    public string DetailHighText { get => _detailHighText; private set => SetProperty(ref _detailHighText, value); }
    public string DetailLowText { get => _detailLowText; private set => SetProperty(ref _detailLowText, value); }
    public string DetailUpDaysText { get => _detailUpDaysText; private set => SetProperty(ref _detailUpDaysText, value); }
    public IReadOnlyList<ChartPoint> DetailChartPoints { get => _detailChartPoints; private set => SetProperty(ref _detailChartPoints, value); }
    public Brush DetailChartAccent { get => _detailChartAccent; private set => SetProperty(ref _detailChartAccent, value); }

    public override Task RefreshAsync() => _session.RefreshAllAsync();

    private void OpenDetail(string benchmarkId)
    {
        _detailBenchmarkId = Benchmarks.Get(benchmarkId).Id;
        _detailRange = "1y";
        SyncRangeOptions();
        IsDetailOpen = true;
        RebuildDetail();
    }

    private void CloseDetail()
    {
        if (!IsDetailOpen) return;
        IsDetailOpen = false;
    }

    private void SyncRangeOptions()
    {
        foreach (var option in DetailRangeOptions) option.IsSelected = option.Key == _detailRange;
    }

    private void OnHistoryChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        RebuildCards();
        if (IsDetailOpen) RebuildDetail();
    }

    private void RebuildCards()
    {
        var cards = new List<IndexCardUi>();
        foreach (var benchmark in Benchmarks.All)
        {
            var series = _session.GetSeries(benchmark.Id);
            if (series is null || series.Points.Count == 0)
            {
                cards.Add(new IndexCardUi
                {
                    BenchmarkId = benchmark.Id,
                    Name = benchmark.Name,
                    ChartPoints = [],
                    LatestValueText = "--",
                    LatestDateText = _session.IsBusy ? "正在载入官方指数…" : "暂无数据",
                    OneYearText = "--",
                    OneYearBrush = UiPalette.Muted,
                    Accent = UiPalette.Accent,
                    RangeText = "",
                    IsFromCache = false,
                });
                continue;
            }
            var visible = VisibleFor(series, "1y");
            var oneYearReturn = visible.Count > 1 ? (visible[^1].Close / visible[0].Close - 1) * 100 : (double?)null;
            cards.Add(new IndexCardUi
            {
                BenchmarkId = benchmark.Id,
                Name = benchmark.Name,
                ChartPoints = visible.Select(x => new ChartPoint(x.Date, x.Close, x.Close, x.DailyReturnPct, x.CumulativeReturnPct)).ToList(),
                LatestValueText = visible[^1].Close.ToString("F4", System.Globalization.CultureInfo.InvariantCulture),
                LatestDateText = $"截至 {visible[^1].Date:yyyy-MM-dd}",
                OneYearText = $"近1年 {UiFormat.SignedPct(oneYearReturn, 2)}",
                OneYearBrush = UiPalette.ReturnBrush(oneYearReturn),
                Accent = oneYearReturn is null ? UiPalette.Accent : UiPalette.ReturnBrush(oneYearReturn),
                RangeText = $"近1年 · {visible.Count:N0} 个交易日",
                IsFromCache = series.IsFromCache,
            });
        }
        Cards = cards;
    }

    private void RebuildDetail()
    {
        var benchmark = Benchmarks.Get(_detailBenchmarkId);
        DetailTitle = benchmark.Name;
        var series = _session.GetSeries(benchmark.Id);
        if (series is null || series.Points.Count == 0)
        {
            DetailBadgeText = "等待数据";
            DetailChartPoints = [];
            DetailSourceLine = _session.IsBusy ? "正在载入官方指数…" : "暂无该指数数据";
            DetailRangeText = "";
            DetailPeriodReturnText = "--";
            DetailPeriodReturnBrush = UiPalette.Muted;
            DetailLatestDailyText = "--";
            DetailLatestEggsText = "--";
            DetailHighText = "--";
            DetailLowText = "--";
            DetailUpDaysText = "--";
            DetailChartAccent = UiPalette.Accent;
            return;
        }
        DetailBadgeText = series.IsFromCache ? "缓存 · 官方指数" : "官方财富指数";
        var visible = VisibleFor(series, _detailRange);
        var periodReturn = visible.Count > 1 ? (visible[^1].Close / visible[0].Close - 1) * 100 : (double?)null;
        var latest = visible[^1];
        DetailChartPoints = visible.Select(x => new ChartPoint(x.Date, x.Close, x.Close, x.DailyReturnPct, x.CumulativeReturnPct)).ToList();
        DetailChartAccent = periodReturn is null ? UiPalette.Accent : UiPalette.ReturnBrush(periodReturn);
        DetailRangeText = $"{visible[0].Date:yyyy-MM-dd} → {visible[^1].Date:yyyy-MM-dd} · {visible.Count:N0} 个交易日";
        DetailPeriodReturnText = UiFormat.SignedPct(periodReturn, 2);
        DetailPeriodReturnBrush = UiPalette.ReturnBrush(periodReturn);
        DetailLatestDailyText = UiFormat.SignedPct(latest.DailyReturnPct, 2);
        DetailLatestDailyBrush = UiPalette.ReturnBrush(latest.DailyReturnPct);
        DetailLatestEggsText = UiFormat.Eggs(latest.Eggs);
        DetailHighText = visible.Max(x => x.Close).ToString("F4", System.Globalization.CultureInfo.InvariantCulture);
        DetailLowText = visible.Min(x => x.Close).ToString("F4", System.Globalization.CultureInfo.InvariantCulture);
        var validDays = visible.Where(x => x.DailyReturnPct is not null).ToList();
        var upDays = validDays.Count(x => x.DailyReturnPct > 0);
        DetailUpDaysText = validDays.Count > 0 ? $"{upDays} / {validDays.Count}（{upDays * 100.0 / validDays.Count:F0}%）" : "--";
        DetailSourceLine = $"数据来源：中债金融估值中心  ·  {benchmark.Name}（{benchmark.Variant}）  ·  截至 {latest.Date:yyyy-MM-dd}";
    }

    private static IReadOnlyList<DailyReturn> VisibleFor(IndexSeries series, string rangeKey)
    {
        var daily = IndexAnalytics.BuildDailySeries(series);
        var start = IndexAnalytics.StartDateFor(series, rangeKey) ?? series.FirstDate;
        var visible = IndexAnalytics.SliceDaily(daily, start);
        return visible.Count == 0 ? IndexAnalytics.SliceDaily(daily, series.FirstDate) : visible;
    }
}
