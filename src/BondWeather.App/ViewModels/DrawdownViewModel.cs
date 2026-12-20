using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Services;
using BondWeather.App.Ui;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

public sealed class DrawdownViewModel : PageViewModelBase
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private readonly HistorySession _session;
    private readonly AppSettings _settings;
    private double _appliedThreshold;
    private string _thresholdText;
    private string _validationMessage = "";
    private IReadOnlyList<ChartPoint> _chartPoints = [];
    private IReadOnlyList<ChartPoint> _yieldPoints = [];
    private IReadOnlyList<DrawdownEpisodeUi> _episodes = [];
    private string _benchmarkName = "中债-新综合指数";
    private string _sourceLine = "正在载入官方指数…";
    private string _badgeText = "官方指数";
    private string _episodeCountText = "--";
    private string _episodeCountSub = "";
    private string _deepestText = "--";
    private string _deepestSub = "";
    private string _currentText = "--";
    private string _currentSub = "";
    private string _maxUnderwaterText = "--";
    private string _emptyMessage = "";
    private string _yieldSourceLine = "正在载入十年期国债收益率…";
    private string _yieldLatestText = "--";
    private string _yieldLatestChangeText = "";
    private bool _hasEpisodes;
    private bool _isEpisodesPopupOpen;
    private Brush _deepestBrush = UiPalette.Danger;
    private Brush _currentBrush = UiPalette.Muted;

    public DrawdownViewModel(HistorySession session, AppSettings settings)
    {
        _session = session;
        _settings = settings;
        _appliedThreshold = Math.Clamp(settings.DrawdownThresholdPct, 0.01, 50);
        _thresholdText = _appliedThreshold.ToString("0.##", Inv);
        Eyebrow = "DRAWDOWN LAB  ·  历史回撤";
        Title = "回撤统计";
        Subtitle = "自定义回撤阈值，找出历史走势中所有达到阈值的日期段、最深回撤与修复用时。";
        _session.Changed += (_, _) => OnHistoryChanged();
        ApplyThresholdCommand = new RelayCommand(ApplyThreshold);
        SelectBenchmarkCommand = new RelayCommand(p =>
        {
            if (p is string id) _session.SelectedBenchmarkId = id;
        });
        foreach (var benchmark in Benchmarks.All)
            BenchmarkOptions.Add(new OptionUi { Key = benchmark.Id, Label = benchmark.Name });
        QuickThresholdCommand = new RelayCommand(p =>
        {
            if (p is not string text) return;
            ThresholdText = text;
            ApplyThreshold();
        });
        RefreshCommand = new AsyncRelayCommand(() => _session.RefreshAllAsync());
        OpenEpisodesCommand = new RelayCommand(() => IsEpisodesPopupOpen = true);
        CloseEpisodesCommand = new RelayCommand(() => IsEpisodesPopupOpen = false);
        OnHistoryChanged();
    }

    public ICommand OpenEpisodesCommand { get; }
    public ICommand CloseEpisodesCommand { get; }
    public ICommand ApplyThresholdCommand { get; }
    public ICommand QuickThresholdCommand { get; }
    public ICommand SelectBenchmarkCommand { get; }
    public ObservableCollection<OptionUi> BenchmarkOptions { get; } = [];
    public DrawdownReport? Report { get; private set; }
    public string BenchmarkDescription => Benchmarks.Get(_session.SelectedBenchmarkId).Description;

    public double AppliedThreshold
    {
        get => _appliedThreshold;
        private set => SetProperty(ref _appliedThreshold, value);
    }

    public string ThresholdText
    {
        get => _thresholdText;
        set
        {
            if (SetProperty(ref _thresholdText, value ?? "")) ValidationMessage = "";
        }
    }

    public string ValidationMessage
    {
        get => _validationMessage;
        private set
        {
            if (SetProperty(ref _validationMessage, value)) Raise(nameof(HasValidationMessage));
        }
    }

    public bool HasValidationMessage => ValidationMessage.Length > 0;
    public IReadOnlyList<ChartPoint> ChartPoints { get => _chartPoints; private set => SetProperty(ref _chartPoints, value); }
    public IReadOnlyList<ChartPoint> YieldPoints { get => _yieldPoints; private set => SetProperty(ref _yieldPoints, value); }
    public string YieldSourceLine { get => _yieldSourceLine; private set => SetProperty(ref _yieldSourceLine, value); }
    public string YieldLatestText { get => _yieldLatestText; private set => SetProperty(ref _yieldLatestText, value); }
    public string YieldLatestChangeText { get => _yieldLatestChangeText; private set => SetProperty(ref _yieldLatestChangeText, value); }
    public IReadOnlyList<DrawdownEpisodeUi> Episodes { get => _episodes; private set => SetProperty(ref _episodes, value); }
    public string BenchmarkName { get => _benchmarkName; private set => SetProperty(ref _benchmarkName, value); }
    public string SourceLine { get => _sourceLine; private set => SetProperty(ref _sourceLine, value); }
    public string BadgeText { get => _badgeText; private set => SetProperty(ref _badgeText, value); }
    public string EpisodeCountText { get => _episodeCountText; private set => SetProperty(ref _episodeCountText, value); }
    public string EpisodeCountSub { get => _episodeCountSub; private set => SetProperty(ref _episodeCountSub, value); }
    public string DeepestText { get => _deepestText; private set => SetProperty(ref _deepestText, value); }
    public string DeepestSub { get => _deepestSub; private set => SetProperty(ref _deepestSub, value); }
    public string CurrentText { get => _currentText; private set => SetProperty(ref _currentText, value); }
    public string CurrentSub { get => _currentSub; private set => SetProperty(ref _currentSub, value); }
    public string MaxUnderwaterText { get => _maxUnderwaterText; private set => SetProperty(ref _maxUnderwaterText, value); }
    public string EmptyMessage { get => _emptyMessage; private set => SetProperty(ref _emptyMessage, value); }
    public bool HasEpisodes { get => _hasEpisodes; private set { if (SetProperty(ref _hasEpisodes, value)) { Raise(nameof(ShowEmptyMessage)); Raise(nameof(EpisodesPopupBadge)); } } }
    public bool IsEpisodesPopupOpen
    {
        get => _isEpisodesPopupOpen;
        private set => SetProperty(ref _isEpisodesPopupOpen, value);
    }
    public string EpisodesPopupBadge => $"共 {Episodes.Count:N0} 段";
    public string EpisodesPopupSubtitle => $"回撤 ≥ {AppliedThreshold:0.###}%  ·  按峰值日倒序  ·  观察基准：{BenchmarkName}";
    public string EpisodesPopupHint => "按峰值日倒序排列；超出阈值的区间以“回撤首次达到阈值”到“最后一个仍处于阈值的交易日”为界。";
    public bool ShowEmptyMessage => !HasEpisodes && ChartPoints.Count > 0 && !IsBusy;
    public bool HasData => ChartPoints.Count > 0;
    public bool IsEmpty => !IsBusy && !HasData;
    public Brush DeepestBrush { get => _deepestBrush; private set => SetProperty(ref _deepestBrush, value); }
    public Brush CurrentBrush { get => _currentBrush; private set => SetProperty(ref _currentBrush, value); }

    public override Task RefreshAsync() => _session.RefreshAllAsync();

    public int ExportEpisodesCsv(string path)
    {
        if (Report is null) return 0;
        var builder = new StringBuilder();
        builder.AppendLine("序号,观察基准,阈值(%),历史峰值日,超限开始日,超限结束日,谷底日,恢复日,最大回撤(%),低于阈值交易日数,峰值到谷底交易日数,峰值到修复交易日数,是否进行中");
        foreach (var e in Report.Episodes)
        {
            builder.Append(e.Number).Append(',');
            builder.Append('"').Append(BenchmarkName.Replace("\"", "\"\"")).Append("\",");
            builder.Append(Report.ThresholdPct.ToString("0.###", Inv)).Append(',');
            builder.Append(e.PeakDate.ToString("yyyy-MM-dd", Inv)).Append(',');
            builder.Append(e.StartDate.ToString("yyyy-MM-dd", Inv)).Append(',');
            builder.Append(e.EndDate.ToString("yyyy-MM-dd", Inv)).Append(',');
            builder.Append(e.TroughDate.ToString("yyyy-MM-dd", Inv)).Append(',');
            builder.Append(e.RecoveryDate?.ToString("yyyy-MM-dd", Inv) ?? "尚未收复").Append(',');
            builder.Append(e.MaxDrawdownPct.ToString("F4", Inv)).Append(',');
            builder.Append(e.DaysBelowThreshold).Append(',');
            builder.Append(e.PeakToTroughTradingDays).Append(',');
            builder.Append(e.PeakToRecoveryTradingDays).Append(',');
            builder.AppendLine(e.IsOngoing ? "是" : "否");
        }
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        return Report.Episodes.Count;
    }

    private void ApplyThreshold()
    {
        var raw = (ThresholdText ?? "").Trim().Replace("％", "%").Replace(" ", "");
        if (raw.EndsWith("%", StringComparison.Ordinal)) raw = raw[..^1];
        if (!double.TryParse(raw, NumberStyles.Float, Inv, out var value) || value <= 0 || value > 50)
        {
            ValidationMessage = "请输入大于 0 且不超过 50 的数值，例如 1 或 1.5%。";
            return;
        }
        ValidationMessage = "";
        value = Math.Round(value, 3);
        ThresholdText = value.ToString("0.###", Inv);
        AppliedThreshold = value;
        _settings.DrawdownThresholdPct = value;
        _settings.Save();
        Rebuild();
    }

    private void OnHistoryChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        foreach (var option in BenchmarkOptions) option.IsSelected = option.Key == _session.SelectedBenchmarkId;
        Rebuild();
        Raise(nameof(ShowEmptyMessage));
    }

    private void Rebuild()
    {
        RebuildYield();
        var series = _session.CurrentSeries;
        var benchmark = Benchmarks.Get(_session.SelectedBenchmarkId);
        BenchmarkName = benchmark.Name;
        Raise(nameof(BenchmarkDescription));
        if (series is null || series.Points.Count == 0)
        {
            Report = null;
            ChartPoints = [];
            Episodes = [];
            HasEpisodes = false;
            SourceLine = _session.IsBusy ? "正在载入官方指数…" : "暂无历史指数数据";
            BadgeText = "等待数据";
            Notice = null;
            ResetSummary();
            RaiseDataState();
            return;
        }

        BadgeText = series.IsFromCache ? "缓存 · 官方指数" : "官方指数";
        SourceLine = $"中债金融估值中心  ·  {benchmark.Name}（{benchmark.Variant}）  ·  全历史 {series.FirstDate:yyyy-MM-dd} 至 {series.LastDate:yyyy-MM-dd}";
        Notice = series.Notice;
        var report = IndexAnalytics.AnalyzeDrawdown(series.Points, AppliedThreshold);
        Report = report;
        ChartPoints = report.Points.Select(p => new ChartPoint(
            p.Date, p.DrawdownPct, p.Close, DrawdownPct: p.DrawdownPct, RunningPeak: p.RunningPeak)).ToList();
        Episodes = report.Episodes.OrderByDescending(x => x.PeakDate).Select(BuildEpisodeRow).ToList();
        HasEpisodes = Episodes.Count > 0;
        EpisodeCountText = $"{report.Episodes.Count:N0} 段";
        EpisodeCountSub = $"回撤达到或超过 {AppliedThreshold:0.###}% 的历史区间";
        if (report.DeepestEpisode is { } deepest)
        {
            DeepestText = $"-{deepest.MaxDrawdownPct:F2}%";
            DeepestSub = $"{deepest.PeakDate:yyyy-MM-dd} → {deepest.TroughDate:yyyy-MM-dd}";
            DeepestBrush = UiPalette.Danger;
        }
        else
        {
            DeepestText = "--";
            DeepestSub = "没有符合条件的回撤区间";
            DeepestBrush = UiPalette.Muted;
        }
        CurrentText = UiFormat.SignedPct(report.CurrentDrawdownPct, 2);
        CurrentSub = $"距 {report.CurrentPeakDate:yyyy-MM-dd} 前高";
        CurrentBrush = report.CurrentDrawdownPct < -0.0005 ? UiPalette.Danger : UiPalette.Muted;
        MaxUnderwaterText = $"{report.MaxUnderwaterTradingDays:N0} 个交易日";
        EmptyMessage = $"当前区间内没有回撤达到或超过 {AppliedThreshold:0.###}% 的日期段，可尝试降低阈值。";
        RaiseDataState();
    }

    private void RebuildYield()
    {
        var yields = _session.TenYearYields;
        if (yields.Count == 0)
        {
            YieldPoints = [];
            YieldLatestText = "--";
            YieldLatestChangeText = "";
            YieldSourceLine = !string.IsNullOrWhiteSpace(_session.TenYearYieldError)
                ? _session.TenYearYieldError!
                : _session.IsBusy ? "正在载入十年期国债收益率…" : "暂无十年期国债收益率数据";
            return;
        }
        var points = new List<ChartPoint>(yields.Count);
        for (var i = 0; i < yields.Count; i++)
        {
            double? changeBp = i > 0 ? (yields[i].YieldPct - yields[i - 1].YieldPct) * 100.0 : null;
            points.Add(new ChartPoint(yields[i].Date, yields[i].YieldPct, yields[i].YieldPct, DailyReturnPct: changeBp));
        }
        YieldPoints = points;
        var last = yields[^1];
        YieldLatestText = $"{last.YieldPct:F3}%";
        YieldLatestChangeText = points[^1].DailyReturnPct is { } change
            ? $"日变动 {UiFormat.Signed(change, 1)}BP"
            : "";
        YieldSourceLine = $"中债国债收益率曲线（10年）  ·  {yields[0].Date:yyyy-MM-dd} 至 {last.Date:yyyy-MM-dd}  ·  {yields.Count:N0} 个交易日";
    }

    private void ResetSummary()
    {
        EpisodeCountText = "--";
        EpisodeCountSub = "";
        DeepestText = "--";
        DeepestSub = "";
        CurrentText = "--";
        CurrentSub = "";
        MaxUnderwaterText = "--";
        EmptyMessage = "";
    }

    private void RaiseDataState()
    {
        Raise(nameof(HasData));
        Raise(nameof(IsEmpty));
        Raise(nameof(ShowEmptyMessage));
        Raise(nameof(BenchmarkDescription));
        Raise(nameof(EpisodesPopupBadge));
        Raise(nameof(EpisodesPopupSubtitle));
    }

    private static DrawdownEpisodeUi BuildEpisodeRow(DrawdownEpisode episode)
    {
        return new DrawdownEpisodeUi
        {
            Number = episode.Number,
            BelowPeriod = $"{episode.StartDate:yyyy-MM-dd} → {episode.EndDate:yyyy-MM-dd}",
            PeakToTrough = $"{episode.PeakDate:yyyy-MM-dd} → {episode.TroughDate:yyyy-MM-dd}",
            Recovery = episode.RecoveryDate is null ? "尚未收复" : episode.RecoveryDate.Value.ToString("yyyy-MM-dd"),
            Depth = $"-{episode.MaxDrawdownPct:F2}%",
            Duration = $"{episode.PeakToRecoveryTradingDays} 个交易日",
            Status = episode.IsOngoing ? "进行中" : "已修复",
            StatusBrush = episode.IsOngoing ? UiPalette.Warning : UiPalette.Accent,
            SubNote = $"低于阈值 {episode.DaysBelowThreshold} 个交易日；峰值到谷底 {episode.PeakToTroughTradingDays} 个交易日",
            Source = episode,
        };
    }
}
