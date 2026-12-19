namespace BondWeather.Core.Models;

public sealed record MarketStats(
    int TotalCount,
    int UpCount,
    int DownCount,
    int FlatCount,
    int NoQuoteCount,
    double UpShare,
    WeatherKind Weather,
    double? MedianYieldChangeBp,
    double? MedianPriceReturnPct,
    double? MedianCarryPct,
    double? MedianTotalReturnPct,
    double? MedianEggs,
    double? LowEggs,
    double? HighEggs,
    double? UpShareLower = null,
    double? UpShareUpper = null)
{
    public int ValidCount => UpCount + DownCount + FlatCount;
    public bool HasQuotes => ValidCount > 0;
    public int Confidence => ValidCount >= 12 ? 2 : ValidCount >= 5 ? 1 : ValidCount >= 1 ? 0 : -1;
    public string ConfidenceText => Confidence switch
    {
        2 => "样本充足",
        1 => "样本一般",
        0 => "样本较少",
        _ => "暂无昨收参考",
    };
}

public sealed record CategorySummary(BondGroup Group, string Name, string Subtitle, MarketStats Stats);

public sealed record MatrixCell(
    string RowKey,
    string RowLabel,
    string ColumnLabel,
    BondGroup Group,
    MarketStats Stats);

public sealed record MatrixRow(
    string Key,
    string Label,
    string Hint,
    IReadOnlyList<MatrixCell> Cells);

public sealed record MatrixSection(
    string Key,
    string Title,
    string Subtitle,
    IReadOnlyList<string> Columns,
    IReadOnlyList<MatrixRow> Rows);

public sealed record EstimateGroup(
    string Key,
    BondGroup Group,
    string Title,
    string Subtitle,
    string DurationHint,
    MarketStats Stats,
    string? ExtraLabel = null,
    FundReturnRange? FundRange = null);

/// <summary>
/// Fund-level daily return range. The centre uses daily coupon accrual plus the
/// duration/convexity price effect; endpoints also allow for duration dispersion
/// and typical bond-fund leverage.
/// </summary>
public sealed record FundReturnRange(
    double BenchmarkYieldChangeBp,
    double DailyCarryPct,
    double LowReturnPct,
    double HighReturnPct,
    double CenterReturnPct,
    int LowEggs,
    int HighEggs,
    double MidEggs,
    double DurationLow,
    double DurationHigh,
    double EffectiveDurationHigh,
    double MedianDuration,
    double Convexity,
    double MaxLeverage,
    int ValidCount,
    string BenchmarkSource);

public sealed record MarketAnalysis(
    DateTime SourceTime,
    DateTime FetchedAt,
    int TotalCount,
    int ClassifiedCount,
    IReadOnlyList<CategorySummary> Categories,
    IReadOnlyList<MatrixSection> Sections,
    IReadOnlyList<EstimateGroup> EstimateGroups,
    IReadOnlyList<BondQuote> Bonds,
    bool IsFromCache,
    string? Notice);

public sealed record IndexPoint(DateTime Date, double Close);

public sealed record IndexSeries
{
    public required string BenchmarkId { get; init; }
    public required string DisplayName { get; init; }
    public required string SourceId { get; init; }
    public required IReadOnlyList<IndexPoint> Points { get; init; }
    public DateTime FetchedAt { get; init; }
    public bool IsFromCache { get; init; }
    public string? Notice { get; init; }
    public DateTime FirstDate => Points.Count == 0 ? default : Points[0].Date;
    public DateTime LastDate => Points.Count == 0 ? default : Points[^1].Date;
}

public sealed record DailyReturn(
    DateTime Date,
    double Close,
    double? DailyReturnPct,
    double? Eggs,
    double? CumulativeReturnPct);

public sealed record DrawdownPoint(
    DateTime Date,
    double Close,
    double RunningPeak,
    double DrawdownPct);

public sealed record DrawdownEpisode(
    int Number,
    DateTime PeakDate,
    DateTime StartDate,
    DateTime EndDate,
    DateTime TroughDate,
    DateTime? RecoveryDate,
    double MaxDrawdownPct,
    int PeakToTroughTradingDays,
    int PeakToRecoveryTradingDays,
    int DaysBelowThreshold,
    bool IsOngoing);

public sealed record DrawdownReport(
    double ThresholdPct,
    IReadOnlyList<DrawdownPoint> Points,
    IReadOnlyList<DrawdownEpisode> Episodes,
    double CurrentDrawdownPct,
    DateTime CurrentPeakDate,
    DrawdownEpisode? DeepestEpisode,
    int MaxUnderwaterTradingDays);
