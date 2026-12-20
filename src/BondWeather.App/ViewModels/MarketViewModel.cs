using System.Collections.ObjectModel;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Services;
using BondWeather.App.Ui;
using BondWeather.Core;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

public sealed class MarketViewModel : PageViewModelBase
{
    private readonly MarketSession _session;
    private readonly HistorySession _historySession;
    private IReadOnlyList<BondRowUi> _allBonds = [];
    private IReadOnlyList<BondRowUi> _popupBonds = [];
    private BondGroup _popupGroup;
    private string _popupRowKey = "";
    private string _popupBucket = "";
    private string _popupSearchText = "";
    private string _popupTitle = "";
    private string _popupResultText = "";
    private bool _isPopupOpen;
    private bool _isCompact = true;
    private string _snapshotLine = "等待最新行情…";
    private string _fetchedLine = "";
    private string _coverageText = "正在载入市场样本…";
    private string _badgeText = "实时快照";
    private bool _isFromCache;
    private bool _isMonthPopupOpen;
    private bool _isMonthLoading;
    private string _monthTitle = "";
    private string _monthSubtitle = "";
    private string _monthError = "";
    private IReadOnlyList<MonthWeatherCellUi> _monthCells = [];
    private BondGroup _monthGroup;
    private int _monthYear;
    private int _monthMonth;
    private DateTime _monthLatestDate;
    private int _monthRequestVersion;
    private string _monthPeriodText = "";
    private bool _canGoNextMonth;

    public MarketViewModel(MarketSession session, EstimateViewModel estimate, HistorySession historySession,
        HistoryViewModel history, DrawdownViewModel drawdown, ValuationViewModel valuation)
    {
        _session = session;
        _historySession = historySession;
        Estimate = estimate;
        History = history;
        Drawdown = drawdown;
        Valuation = valuation;
        Eyebrow = "MARKET WEATHER  ·  实时";
        Title = "债市晴雨表";
        Subtitle = "上方是三大官方指数近一年走势，天气卡可点击回顾各月晴雨；下方默认缩略表快速看红绿，展开后可点击格子查看样本。";
        _session.Changed += (_, _) => OnSessionChanged();

        ToggleModeCommand = new RelayCommand(ToggleMode);
        ClosePopupCommand = new RelayCommand(ClosePopup);
        ClearPopupSearchCommand = new RelayCommand(() => PopupSearchText = "");
        OpenMonthCommand = new RelayCommand(p =>
        {
            if (p is CategoryCardUi card) _ = OpenMonthAsync(card);
        });
        CloseMonthCommand = new RelayCommand(CloseMonthPopup);
        PreviousMonthCommand = new RelayCommand(_ => StepMonth(-1));
        NextMonthCommand = new RelayCommand(_ => StepMonth(1));
        RefreshCommand = new AsyncRelayCommand(() => _session.RefreshAsync());
        OnSessionChanged();
    }

    public ObservableCollection<CategoryCardUi> Categories { get; } = [];
    public ObservableCollection<MatrixSectionUi> Sections { get; } = [];
    public EstimateViewModel Estimate { get; }
    public HistoryViewModel History { get; }
    public DrawdownViewModel Drawdown { get; }
    public ValuationViewModel Valuation { get; }
    public ICommand ToggleModeCommand { get; }
    public ICommand ClosePopupCommand { get; }
    public ICommand ClearPopupSearchCommand { get; }
    public ICommand OpenMonthCommand { get; }
    public ICommand CloseMonthCommand { get; }
    public ICommand PreviousMonthCommand { get; }
    public ICommand NextMonthCommand { get; }

    public bool IsMonthPopupOpen
    {
        get => _isMonthPopupOpen;
        private set
        {
            if (SetProperty(ref _isMonthPopupOpen, value))
            {
                Raise(nameof(HasMonthCells));
            }
        }
    }

    public bool IsMonthLoading { get => _isMonthLoading; private set => SetProperty(ref _isMonthLoading, value); }
    public string MonthTitle { get => _monthTitle; private set => SetProperty(ref _monthTitle, value); }
    public string MonthSubtitle { get => _monthSubtitle; private set => SetProperty(ref _monthSubtitle, value); }
    public string MonthPeriodText { get => _monthPeriodText; private set => SetProperty(ref _monthPeriodText, value); }
    public bool CanGoNextMonth { get => _canGoNextMonth; private set => SetProperty(ref _canGoNextMonth, value); }
    public string MonthError
    {
        get => _monthError;
        private set
        {
            if (SetProperty(ref _monthError, value)) Raise(nameof(HasMonthError));
        }
    }
    public bool HasMonthError => !string.IsNullOrWhiteSpace(MonthError);
    public IReadOnlyList<MonthWeatherCellUi> MonthCells
    {
        get => _monthCells;
        private set
        {
            if (SetProperty(ref _monthCells, value)) Raise(nameof(HasMonthCells));
        }
    }
    public bool HasMonthCells => IsMonthPopupOpen && MonthCells.Count > 0;

    public bool IsCompact
    {
        get => _isCompact;
        private set
        {
            if (!SetProperty(ref _isCompact, value)) return;
            Raise(nameof(IsExpanded));
            Raise(nameof(ModeButtonText));
            Raise(nameof(ModeDescription));
        }
    }

    public bool IsExpanded => !IsCompact;
    public string ModeButtonText => IsCompact ? "展开明细视图" : "收起为缩略表";
    public string ModeDescription => IsCompact
        ? "缩略表只显示红绿方向；点击上方天气卡可看各月晴雨，点击矩阵格子不会打开样本。"
        : "展开视图：点击上方天气卡可看各月晴雨；点击矩阵格子弹出债券样本明细，悬停不显示提示。";

    public IReadOnlyList<BondRowUi> PopupBonds
    {
        get => _popupBonds;
        private set
        {
            if (SetProperty(ref _popupBonds, value))
            {
                Raise(nameof(HasPopupBonds));
                Raise(nameof(HasPopupNoMatches));
            }
        }
    }

    public bool IsPopupOpen
    {
        get => _isPopupOpen;
        private set
        {
            if (SetProperty(ref _isPopupOpen, value))
            {
                Raise(nameof(HasPopupBonds));
                Raise(nameof(HasPopupNoMatches));
            }
        }
    }

    public bool HasPopupBonds => IsPopupOpen && PopupBonds.Count > 0;
    public bool HasPopupNoMatches => IsPopupOpen && PopupBonds.Count == 0;

    public string PopupSearchText
    {
        get => _popupSearchText;
        set
        {
            if (SetProperty(ref _popupSearchText, value ?? "")) ApplyPopupFilter();
        }
    }

    public string PopupTitle
    {
        get => _popupTitle;
        private set => SetProperty(ref _popupTitle, value);
    }

    public string PopupResultText
    {
        get => _popupResultText;
        private set => SetProperty(ref _popupResultText, value);
    }

    public string SnapshotLine
    {
        get => _snapshotLine;
        private set => SetProperty(ref _snapshotLine, value);
    }

    public string FetchedLine
    {
        get => _fetchedLine;
        private set => SetProperty(ref _fetchedLine, value);
    }

    public string CoverageText
    {
        get => _coverageText;
        private set => SetProperty(ref _coverageText, value);
    }

    public string BadgeText
    {
        get => _badgeText;
        private set => SetProperty(ref _badgeText, value);
    }

    public bool IsFromCache
    {
        get => _isFromCache;
        private set => SetProperty(ref _isFromCache, value);
    }

    public override Task RefreshAsync() => _session.RefreshAsync();

    /// <summary>Called by the view only for expanded cells. Compact cells are not clickable.</summary>
    public void OpenCell(MatrixCellUi cell)
    {
        if (IsCompact || cell.Cell.Stats.TotalCount == 0) return;
        _popupGroup = cell.Cell.Group;
        _popupRowKey = cell.Cell.RowKey;
        _popupBucket = cell.Cell.ColumnLabel;
        PopupTitle = $"{cell.Cell.Group.ToChinese()} / {cell.Cell.RowLabel} / {cell.Cell.ColumnLabel}";
        _popupSearchText = "";
        Raise(nameof(PopupSearchText));
        IsPopupOpen = true;
        ApplyPopupFilter();
    }

    public void ClosePopup()
    {
        if (!IsPopupOpen) return;
        IsPopupOpen = false;
        PopupBonds = [];
        _popupSearchText = "";
        Raise(nameof(PopupSearchText));
    }

    private void CloseMonthPopup()
    {
        if (!IsMonthPopupOpen) return;
        IsMonthPopupOpen = false;
        MonthCells = [];
        MonthError = "";
        IsMonthLoading = false;
        _monthRequestVersion++;
    }

    private async Task OpenMonthAsync(CategoryCardUi card)
    {
        _monthGroup = card.Group;
        MonthTitle = card.Name;
        MonthSubtitle = "正在读取中债官方收益率曲线…";
        MonthPeriodText = "";
        CanGoNextMonth = false;
        MonthError = "";
        MonthCells = [];
        IsMonthPopupOpen = true;
        _monthLatestDate = _session.Analysis?.SourceTime.Date ?? BeijingClock.Now.Date;
        await LoadMonthAsync(_monthLatestDate.Year, _monthLatestDate.Month);
    }

    private void StepMonth(int delta)
    {
        if (!IsMonthPopupOpen) return;
        var target = new DateTime(_monthYear, _monthMonth, 1).AddMonths(delta);
        var latestMonth = new DateTime(_monthLatestDate.Year, _monthLatestDate.Month, 1);
        if (target > latestMonth) return;
        _ = LoadMonthAsync(target.Year, target.Month);
    }

    private async Task LoadMonthAsync(int year, int month)
    {
        var version = ++_monthRequestVersion;
        var group = _monthGroup;
        _monthYear = year;
        _monthMonth = month;
        MonthPeriodText = $"{year}年{month}月";
        CanGoNextMonth = new DateTime(year, month, 1) < new DateTime(_monthLatestDate.Year, _monthLatestDate.Month, 1);
        MonthSubtitle = "正在读取中债官方收益率曲线…";
        MonthError = "";
        MonthCells = [];
        IsMonthLoading = true;
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var visibleEnd = monthEnd < _monthLatestDate.Date ? monthEnd : _monthLatestDate.Date;
        try
        {
            var data = await _historySession.GetMonthlyWeatherAsync(year, month, _monthLatestDate);
            if (!IsMonthPopupOpen || version != _monthRequestVersion) return;
            if (!data.TryGetValue(group, out var days) || days.Count == 0)
            {
                MonthError = "暂未取得该月的官方曲线数据。";
                return;
            }
            MonthCells = BuildMonthCells(days, monthStart, monthEnd, visibleEnd);
            var tradingDays = days.Count(x => x.Date >= monthStart && x.Date <= visibleEnd && x.HasData);
            MonthSubtitle = $"{monthStart:yyyy-MM-dd} 至 {visibleEnd:yyyy-MM-dd}  ·  {tradingDays} 个交易日";
            if (tradingDays == 0) MonthError = "该月暂无官方曲线数据。";
        }
        catch (Exception ex)
        {
            if (IsMonthPopupOpen && version == _monthRequestVersion)
                MonthError = "该月曲线数据暂不可用：" + MarketSession.FriendlyError(ex);
        }
        finally
        {
            if (IsMonthPopupOpen && version == _monthRequestVersion) IsMonthLoading = false;
        }
    }

    private static IReadOnlyList<MonthWeatherCellUi> BuildMonthCells(
        IReadOnlyList<CurveWeatherDay> days, DateTime monthStart, DateTime monthEnd, DateTime visibleEnd)
    {
        var lookup = days.GroupBy(x => x.Date.Date).ToDictionary(g => g.Key, g => g.Last());
        var gridStart = monthStart.AddDays(-(((int)monthStart.DayOfWeek + 6) % 7));
        var gridEnd = monthEnd.AddDays(6 - (((int)monthEnd.DayOfWeek + 6) % 7));
        var cells = new List<MonthWeatherCellUi>();
        for (var day = gridStart; day <= gridEnd; day = day.AddDays(1))
        {
            var inRange = day >= monthStart && day <= visibleEnd;
            var hasDay = lookup.TryGetValue(day, out var weatherDay);
            var hasWeather = inRange && hasDay && weatherDay!.HasData;
            var weather = hasWeather ? weatherDay!.Weather : WeatherKind.Unknown;
            var label = hasWeather
                ? weather == WeatherKind.Unknown ? "平盘" : weather.ToChinese()
                : inRange ? "休市" : "";
            var (background, border, foreground) = MonthPalette(inRange, hasWeather, weather);
            cells.Add(new MonthWeatherCellUi
            {
                Date = day,
                DateLabel = inRange ? day.ToString("MM/dd") : "",
                IsInRange = inRange,
                HasWeather = hasWeather,
                Weather = weather,
                WeatherLabel = label,
                DetailText = "",
                Background = background,
                Border = border,
                Foreground = foreground,
            });
        }
        return cells;
    }

    private static (Brush Background, Brush Border, Brush Foreground) MonthPalette(
        bool inRange, bool hasWeather, WeatherKind weather)
    {
        if (!inRange) return (UiPalette.Freeze("#F8FAF8"), UiPalette.Freeze("#F0F3F0"), UiPalette.Freeze("#C2CDCA"));
        if (!hasWeather) return (UiPalette.Freeze("#F1F5F2"), UiPalette.Freeze("#E1EAE5"), UiPalette.Freeze("#8A9B98"));
        return weather switch
        {
            WeatherKind.Sunny => (UiPalette.Freeze("#FFF8E8"), UiPalette.Freeze("#F0DFBA"), UiPalette.Freeze("#9A6715")),
            WeatherKind.PartlyCloudy => (UiPalette.Freeze("#F0F8FD"), UiPalette.Freeze("#CFE2EE"), UiPalette.Freeze("#2F607B")),
            WeatherKind.Overcast => (UiPalette.Freeze("#F3F6F7"), UiPalette.Freeze("#D7E1E4"), UiPalette.Freeze("#425B66")),
            WeatherKind.Rainy => (UiPalette.Freeze("#ECF6F2"), UiPalette.Freeze("#C6E2D8"), UiPalette.Freeze("#1E6150")),
            _ => (UiPalette.Freeze("#F6F8F7"), UiPalette.Freeze("#DDE6E3"), UiPalette.Freeze("#6F8381")),
        };
    }

    private void ToggleMode()
    {
        if (IsCompact)
        {
            IsCompact = false;
        }
        else
        {
            ClosePopup();
            IsCompact = true;
        }
    }

    private void ApplyPopupFilter()
    {
        if (!IsPopupOpen) return;
        IEnumerable<BondRowUi> query = _allBonds.Where(x =>
            x.Source.Group == _popupGroup && x.Source.RowKey == _popupRowKey &&
            x.Source.TermBucket == _popupBucket);
        var total = 0;
        var rows = query.ToList();
        total = rows.Count;
        if (!string.IsNullOrWhiteSpace(_popupSearchText))
        {
            var term = _popupSearchText.Trim();
            rows = rows.Where(x =>
                x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Classification.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.BondType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Rating.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        PopupBonds = rows;
        PopupResultText = $"显示 {rows.Count:N0} / {total:N0} 只";
    }

    private void OnSessionChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        Rebuild();
    }

    private void Rebuild()
    {
        var analysis = _session.Analysis;
        if (analysis is null)
        {
            Categories.Clear();
            Sections.Clear();
            _allBonds = [];
            ClosePopup();
            CoverageText = _session.IsBusy ? "正在载入市场样本…" : "暂无行情数据";
            Notice = null;
            return;
        }

        BadgeText = analysis.IsFromCache ? "缓存快照" : "实时快照";
        IsFromCache = analysis.IsFromCache;
        SnapshotLine = $"数据源快照  {UiFormat.DateTimeText(analysis.SourceTime)}";
        FetchedLine = $"本机更新  {UiFormat.DateTimeText(analysis.FetchedAt)}";
        var unclassified = analysis.TotalCount - analysis.ClassifiedCount;
        CoverageText = unclassified > 0
            ? $"全市场去重 {analysis.TotalCount:N0} 只  ·  已分类 {analysis.ClassifiedCount:N0} 只  ·  待分类 {unclassified:N0} 只"
            : $"全市场去重 {analysis.TotalCount:N0} 只  ·  全部完成分类";
        Notice = analysis.Notice;

        Categories.Clear();
        foreach (var category in analysis.Categories)
            Categories.Add(BuildCategoryCard(category));

        Sections.Clear();
        foreach (var section in analysis.Sections)
            Sections.Add(BuildSection(section));

        _allBonds = analysis.Bonds
            .Where(x => x.IsClassified)
            .OrderBy(x => GroupRank(x.Group))
            .ThenBy(x => RowRank(x.Group, x.RowKey))
            .ThenBy(x => x.RemainingYears)
            .ThenBy(x => x.Name, StringComparer.Ordinal)
            .Select(BuildBondRow)
            .ToList();

        if (IsPopupOpen) ApplyPopupFilter();
    }

    private static CategoryCardUi BuildCategoryCard(CategorySummary category)
    {
        var s = category.Stats;
        var palette = WeatherPalette(s.Weather);
        var counts = new List<CountItemUi>
        {
            new() { Label = "涨", Value = s.UpCount.ToString("N0"), Brush = UiPalette.Up },
            new() { Label = "跌", Value = s.DownCount.ToString("N0"), Brush = UiPalette.Down },
            new() { Label = "平", Value = s.FlatCount.ToString("N0"), Brush = UiPalette.Flat },
            new() { Label = "无昨收", Value = s.NoQuoteCount.ToString("N0"), Brush = UiPalette.Subtle },
        };
        return new CategoryCardUi
        {
            Group = category.Group,
            Name = category.Name,
            Subtitle = category.Subtitle,
            Stats = s,
            Weather = s.Weather,
            Background = palette.Background,
            Border = palette.Border,
            Accent = palette.Accent,
            BadgeBackground = palette.BadgeBackground,
            BadgeForeground = palette.BadgeForeground,
            Counts = counts,
        };
    }

    private static (Brush Background, Brush Border, Brush Accent, Brush BadgeBackground, Brush BadgeForeground)
        WeatherPalette(WeatherKind weather) => weather switch
        {
            WeatherKind.Sunny => (UiPalette.Freeze("#FFF8E9"), UiPalette.Freeze("#F0DFBA"), UiPalette.Freeze("#B78020"),
                UiPalette.Freeze("#FBE7B7"), UiPalette.Freeze("#74500F")),
            WeatherKind.PartlyCloudy => (UiPalette.Freeze("#F3F9FD"), UiPalette.Freeze("#D4E5F0"), UiPalette.Freeze("#4D84A5"),
                UiPalette.Freeze("#DDEBF5"), UiPalette.Freeze("#30607A")),
            WeatherKind.Overcast => (UiPalette.Freeze("#F3F6F7"), UiPalette.Freeze("#D7E1E4"), UiPalette.Freeze("#5F7C88"),
                UiPalette.Freeze("#E2EAED"), UiPalette.Freeze("#425B66")),
            WeatherKind.Rainy => (UiPalette.Freeze("#EEF6F3"), UiPalette.Freeze("#CDE0D9"), UiPalette.Freeze("#367C69"),
                UiPalette.Freeze("#D7EAE3"), UiPalette.Freeze("#215E4E")),
            _ => (UiPalette.Freeze("#F6F8F7"), UiPalette.Freeze("#DDE6E3"), UiPalette.Subtle,
                UiPalette.Freeze("#E8EEEC"), UiPalette.Muted),
        };

    private static MatrixSectionUi BuildSection(MatrixSection section)
    {
        var rows = section.Rows.Select(row => new MatrixRowUi
        {
            Label = row.Label,
            Hint = row.Hint,
            ColumnCount = section.Columns.Count,
            Cells = row.Cells.Select(BuildCell).ToList(),
        }).ToList();
        return new MatrixSectionUi
        {
            Title = section.Title,
            Subtitle = section.Subtitle,
            Columns = section.Columns.ToList(),
            Rows = rows,
        };
    }

    private static MatrixCellUi BuildCell(MatrixCell cell)
    {
        var s = cell.Stats;
        if (s.TotalCount == 0) return MatrixCellUi.Empty(cell);
        if (s.ValidCount == 0)
        {
            return new MatrixCellUi
            {
                Cell = cell,
                Glyph = "·",
                PriceText = "无昨收参考",
                SubText = $"共 {s.TotalCount:N0} 只",
                Background = UiPalette.Freeze("#F6F8F6"),
                Foreground = UiPalette.Subtle,
                Border = UiPalette.Freeze("#E1E8E4"),
                Tooltip = "",
            };
        }

        var v = s.MedianPriceReturnPct ?? 0;
        var magnitude = Math.Abs(v);
        var style = magnitude < 0.005 ? 0 : magnitude < 0.05 ? 1 : 2;
        Brush background, foreground, border;
        string glyph;
        if (v > 0.0005)
        {
            glyph = "▲";
            (background, foreground, border) = style switch
            {
                0 => (UiPalette.Freeze("#FCEEEB"), UiPalette.Freeze("#A84435"), UiPalette.Freeze("#F1CFC8")),
                1 => (UiPalette.Freeze("#F7D6D0"), UiPalette.Freeze("#8E3024"), UiPalette.Freeze("#E9B8AE")),
                _ => (UiPalette.Freeze("#DF6857"), Brushes.White, UiPalette.Freeze("#CD5848")),
            };
        }
        else if (v < -0.0005)
        {
            glyph = "▼";
            (background, foreground, border) = style switch
            {
                0 => (UiPalette.Freeze("#EAF5F0"), UiPalette.Freeze("#256D59"), UiPalette.Freeze("#C6E3D8")),
                1 => (UiPalette.Freeze("#CBEADF"), UiPalette.Freeze("#145C49"), UiPalette.Freeze("#A6D6C5")),
                _ => (UiPalette.Freeze("#2E9A7D"), Brushes.White, UiPalette.Freeze("#227F67")),
            };
        }
        else
        {
            glyph = "—";
            background = UiPalette.Freeze("#F0F4F2");
            foreground = UiPalette.Freeze("#627572");
            border = UiPalette.Freeze("#D5E0DB");
        }

        return new MatrixCellUi
        {
            Cell = cell,
            Glyph = glyph,
            PriceText = PriceText(s.MedianPriceReturnPct),
            SubText = $"{s.ValidCount:N0}只 · {ShortBp(s.MedianYieldChangeBp)}",
            Background = background,
            Foreground = foreground,
            Border = border,
            Tooltip = "",
        };
    }

    private static string PriceText(double? value)
    {
        if (value is null) return "--";
        return Math.Abs(value.Value) < 0.01
            ? UiFormat.SignedPct(value, 3)
            : UiFormat.SignedPct(value, 2);
    }

    private static string ShortBp(double? value)
    {
        if (value is null) return "--";
        var text = UiFormat.Signed(value, 1).Replace("-", "−");
        return text + "BP";
    }

    private static BondRowUi BuildBondRow(BondQuote q)
    {
        var isTinyMove = q.PriceReturnPct is not null && Math.Abs(q.PriceReturnPct.Value) < 0.01;
        var rating = q.Rating;
        if (string.IsNullOrWhiteSpace(rating) || rating is "---" or "--") rating = "未评级";
        return new BondRowUi
        {
            Name = q.Name,
            Code = q.BondCode,
            Classification = $"{q.GroupName} / {q.RowLabel} / {q.TermBucket}",
            BondType = string.IsNullOrWhiteSpace(q.BondType) ? "--" : q.BondType,
            Rating = rating,
            Term = PrettyTerm(q.TermText),
            Yield = UiFormat.Yield(q.LatestYieldPct),
            YieldChange = q.YieldChangeBp is null ? "--" : UiFormat.Signed(q.YieldChangeBp, 2, "BP"),
            Duration = q.ModifiedDuration > 0 ? q.ModifiedDuration.ToString("F2") : "--",
            PriceReturn = q.PriceReturnPct is null ? "--" : UiFormat.SignedPct(q.PriceReturnPct, isTinyMove ? 3 : 2),
            Carry = q.CarryPct is null ? "--" : UiFormat.SignedPct(q.CarryPct, 3),
            Direction = q.Direction.ToChinese(),
            Time = UiFormat.Time(q.TradeTime),
            DirectionBrush = q.Direction == PriceDirection.NoQuote ? UiPalette.Subtle : UiPalette.ReturnBrush(q.PriceReturnPct),
            Source = q,
        };
    }

    private static string PrettyTerm(string term)
    {
        if (string.IsNullOrWhiteSpace(term)) return "--";
        var text = Regex.Replace(term, @"(\d+(?:\.\d+)?)Y", "$1年");
        text = Regex.Replace(text, @"(\d+(?:\.\d+)?)M", "$1月");
        text = Regex.Replace(text, @"(\d+(?:\.\d+)?)D", "$1天");
        return text.Replace("+", " + ");
    }

    private static int GroupRank(BondGroup group) => group switch
    {
        BondGroup.Rates => 0,
        BondGroup.Credit => 1,
        BondGroup.NegotiableCd => 2,
        _ => 3,
    };

    private static int RowRank(BondGroup group, string rowKey)
    {
        var rows = BondTaxonomy.RowsByGroup.TryGetValue(group, out var defs) ? defs : [];
        for (var i = 0; i < rows.Count; i++)
            if (rows[i].Key == rowKey) return i;
        return 99;
    }
}
