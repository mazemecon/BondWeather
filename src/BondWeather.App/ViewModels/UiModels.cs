using System.Windows.Media;
using BondWeather.App.Controls;
using BondWeather.App.Ui;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

public sealed class CountItemUi
{
    public required string Label { get; init; }
    public required string Value { get; init; }
    public required Brush Brush { get; init; }
}

public sealed class CategoryCardUi
{
    public required BondGroup Group { get; init; }
    public required string Name { get; init; }
    public required string Subtitle { get; init; }
    public required MarketStats Stats { get; init; }
    public required WeatherKind Weather { get; init; }
    public required Brush Background { get; init; }
    public required Brush Border { get; init; }
    public required Brush Accent { get; init; }
    public required Brush BadgeBackground { get; init; }
    public required Brush BadgeForeground { get; init; }
    public required IReadOnlyList<CountItemUi> Counts { get; init; }
    public string WeatherLabel => Weather.ToChinese();
    public string PriceText => UiFormat.SignedPct(Stats.MedianPriceReturnPct, 2);
    public Brush PriceBrush => UiPalette.ReturnBrush(Stats.MedianPriceReturnPct);
    public string StatsLine => Stats.HasQuotes
        ? $"上涨占比 {UiFormat.PercentShare(Stats.UpShare)}  ·  中位收益率 {UiFormat.Bp(Stats.MedianYieldChangeBp)}"
        : "等待更多有昨收参考的成交样本";
    public string ConfidenceText => Stats.ConfidenceText;
}

public sealed class IndexCardUi
{
    public required string BenchmarkId { get; init; }
    public required string Name { get; init; }
    public required IReadOnlyList<ChartPoint> ChartPoints { get; init; }
    public required string LatestValueText { get; init; }
    public required string LatestDateText { get; init; }
    public required string OneYearText { get; init; }
    public required Brush OneYearBrush { get; init; }
    public required Brush Accent { get; init; }
    public required string RangeText { get; init; }
    public required bool IsFromCache { get; init; }
    public string ClickHint => "点击查看详情 →";
    public string BadgeText => IsFromCache ? "缓存 · 官方指数" : "官方财富指数";
}

public sealed class MonthWeatherCellUi
{
    public required DateTime Date { get; init; }
    public required string DateLabel { get; init; }
    public required bool IsInRange { get; init; }
    public required bool HasWeather { get; init; }
    public required WeatherKind Weather { get; init; }
    public required string WeatherLabel { get; init; }
    public required string DetailText { get; init; }
    public required Brush Background { get; init; }
    public required Brush Border { get; init; }
    public required Brush Foreground { get; init; }
}

public sealed class MatrixCellUi
{
    public required MatrixCell Cell { get; init; }
    public required string Glyph { get; init; }
    public required string PriceText { get; init; }
    public required string SubText { get; init; }
    public required Brush Background { get; init; }
    public required Brush Foreground { get; init; }
    public required Brush Border { get; init; }
    public required string Tooltip { get; init; }
    public bool IsEnabled => Cell.Stats.TotalCount > 0;
    public bool HasQuotes => Cell.Stats.ValidCount > 0;

    public static MatrixCellUi Empty(MatrixCell cell) => new()
    {
        Cell = cell,
        Glyph = "·",
        PriceText = "暂无样本",
        SubText = "",
        Background = UiPalette.Freeze("#F7F9F7"),
        Foreground = UiPalette.Subtle,
        Border = UiPalette.Freeze("#E5EBE7"),
        Tooltip = $"{cell.RowLabel} · {cell.ColumnLabel}\n暂无债券样本",
    };
}

public sealed class MatrixRowUi
{
    public required string Label { get; init; }
    public required string Hint { get; init; }
    public required IReadOnlyList<MatrixCellUi> Cells { get; init; }
    public int ColumnCount { get; init; }
}

public sealed class MatrixSectionUi
{
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required IReadOnlyList<string> Columns { get; init; }
    public required IReadOnlyList<MatrixRowUi> Rows { get; init; }
    public int ColumnCount => Columns.Count;
}

public sealed class BondRowUi
{
    public required string Name { get; init; }
    public required string Code { get; init; }
    public required string Classification { get; init; }
    public required string BondType { get; init; }
    public required string Rating { get; init; }
    public required string Term { get; init; }
    public required string Yield { get; init; }
    public required string YieldChange { get; init; }
    public required string Duration { get; init; }
    public required string PriceReturn { get; init; }
    public required string Carry { get; init; }
    public required string Direction { get; init; }
    public required string Time { get; init; }
    public required Brush DirectionBrush { get; init; }
    public required BondQuote Source { get; init; }
}

public sealed class EstimateCardUi
{
    public required EstimateGroup Group { get; init; }
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public string ExtraLabel { get; init; } = "";
    public required string DurationHint { get; init; }
    public required MarketStats Stats { get; init; }
    public FundReturnRange? FundRange { get; init; }
    public required Brush Background { get; init; }
    public required Brush Border { get; init; }
    public required Brush Accent { get; init; }
    public required Brush EggBrush { get; init; }
    public required Brush BadgeBackground { get; init; }
    public required Brush BadgeForeground { get; init; }
    public string WeatherLabel => Stats.Weather.ToChinese();
    public bool HasExtraLabel => !string.IsNullOrWhiteSpace(ExtraLabel);
    public double MidEggs => FundRange?.MidEggs ?? 0;
    public bool HasFundRange => FundRange is not null;
    public double RangeFontSize =>
        FundRange is { LowEggs: < 0, HighEggs: > 0 } ? 13.5 : 17.5;

    public string RangeText
    {
        get
        {
            if (FundRange is null) return "-- 个";
            var low = FundRange.LowEggs;
            var high = FundRange.HighEggs;
            if (low == 0 && high == 0) return "0个蛋";
            if (low >= 0 && high > 0)
                return low == high ? $"收蛋{low}个" : $"收蛋{low}~{high}个";
            if (low < 0 && high <= 0)
            {
                var lo = -high;
                var hi = -low;
                return lo == hi ? $"碎蛋{lo}个" : $"碎蛋{lo}~{hi}个";
            }
            return $"碎蛋{-low}~收蛋{high}个";
        }
    }

    public string ReturnRangeText => FundRange is null
        ? "暂无有效样本"
        : $"估算 {UiFormat.SignedPct(FundRange.LowReturnPct, 2)} ~ {UiFormat.SignedPct(FundRange.HighReturnPct, 2)}";
    public string MetaLine => $"{Subtitle}  ·  {DurationHint}";
    public string EggText => Stats.MedianEggs is null ? "-- 蛋" : UiFormat.Eggs(Stats.MedianEggs);
    public string ReturnLine => Stats.MedianTotalReturnPct is null
        ? "暂无昨收参考"
        : $"含票息估算 {UiFormat.Signed(Stats.MedianTotalReturnPct, 3)}%";
    public string PriceLine => Stats.MedianPriceReturnPct is null
        ? "等待有效样本"
        : $"价 {UiFormat.Signed(Stats.MedianPriceReturnPct, 3)}% · 息 {UiFormat.Signed(Stats.MedianCarryPct, 3)}%";
    public string RangeLine => Stats.LowEggs is null || Stats.HighEggs is null
        ? "中间 50%：--"
        : $"中间 50%：{FormatEgg(Stats.LowEggs.Value)} ~ {FormatEgg(Stats.HighEggs.Value)} 蛋";
    public string SampleLine => Stats.ValidCount > 0
        ? $"{Stats.ValidCount} 只有昨收  ·  {Stats.ConfidenceText}"
        : $"{Stats.TotalCount} 只样本，暂无昨收参考";
    public string YieldLine => $"中位收益率 {UiFormat.Bp(Stats.MedianYieldChangeBp)}";
    public string Tooltip => $"{Title}（{Subtitle}）\n有效样本 {Stats.ValidCount} / 共 {Stats.TotalCount} 只\n" +
                             $"上涨 {Stats.UpCount} · 下跌 {Stats.DownCount} · 平盘 {Stats.FlatCount} · 无昨收 {Stats.NoQuoteCount}\n" +
                             $"估算含票息涨跌中位数 {UiFormat.Signed(Stats.MedianTotalReturnPct, 3)}%\n" +
                             $"估算蛋数中位数 {UiFormat.Eggs(Stats.MedianEggs)}；{RangeLine}\n" +
                             "估算 = 逐券修正久期价格变动 + 1 天票息；不代表具体基金净值。";

    private static string FormatEgg(double value)
    {
        var text = UiFormat.Signed(value, 1);
        return text == "--" ? text : text;
    }
}

public sealed class EstimateTableRowUi
{
    public required string Title { get; init; }
    public required string Sample { get; init; }
    public required string Weather { get; init; }
    public required string YieldChange { get; init; }
    public required string PriceReturn { get; init; }
    public required string Carry { get; init; }
    public required string TotalReturn { get; init; }
    public required string Eggs { get; init; }
    public required string Range { get; init; }
    public required Brush ReturnBrush { get; init; }
}

public sealed class DailyRowUi
{
    public required string Date { get; init; }
    public required string Close { get; init; }
    public required string DailyReturn { get; init; }
    public required string Eggs { get; init; }
    public required string Cumulative { get; init; }
    public required Brush DailyBrush { get; init; }
    public required Brush CumulativeBrush { get; init; }
}

public sealed class DrawdownEpisodeUi
{
    public required int Number { get; init; }
    public required string BelowPeriod { get; init; }
    public required string PeakToTrough { get; init; }
    public required string Recovery { get; init; }
    public required string Depth { get; init; }
    public required string Duration { get; init; }
    public required string Status { get; init; }
    public required string SubNote { get; init; }
    public required Brush StatusBrush { get; init; }
    public required DrawdownEpisode Source { get; init; }
}

public sealed class OptionUi : ObservableObject
{
    private bool _isSelected;
    public required string Key { get; init; }
    public required string Label { get; init; }
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed class ModelTipUi
{
    public string Title => "模型怎么算";
    public string Step1 => "01  逐券修正久期：价格变动 ≈ −D × Δ收益率";
    public string Step2 => "02  加入 1 天票息：应计 ≈ 到期收益率 ÷ 365";
    public string Step3 => "03  1 个蛋 = 0.01%：估算蛋数 = 含票息涨跌 ÷ 0.01%";
    public string Footer => "结果为代表性组合估算，不是具体基金净值；实际以基金公司公布为准。";
}
