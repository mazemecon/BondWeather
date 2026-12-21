namespace BondWeather.Core.Models;

/// <summary>One daily price-to-earnings observation of an index (official CSI PE series).</summary>
public sealed record DividendPePoint(DateTime Date, double Pe);

/// <summary>
/// Valuation snapshot parsed from FundDB (韭圈儿) index-valuation detail: PB and
/// dividend yield together with their 10-year percentiles. Only the indices that
/// FundDB actually covers return any values.
/// </summary>
public sealed record DividendFundDbValuation
{
    public double? Pe { get; init; }
    public double? PePercentile { get; init; }
    public double? Pb { get; init; }
    public double? PbPercentile { get; init; }
    public double? PbAverage { get; init; }
    public double? DividendYieldPct { get; init; }
    public double? DividendYieldPercentile { get; init; }
    public double? DividendYieldAverage { get; init; }
    public DateTime? UpdateDate { get; init; }
    public bool HasAny => Pe is not null || Pb is not null || DividendYieldPct is not null;
}

/// <summary>
/// Raw valuation inputs cached per index: the official CSI PE history (used for PE,
/// the valuation percentile, the equity-bond spread and its percentile) plus the
/// optional FundDB PB / dividend-yield snapshot. Nothing derived is stored here.
/// </summary>
public sealed record DividendValuationRaw
{
    public required string IndexId { get; init; }
    /// <summary>Latest official PE (the last point of <see cref="PeHistory"/>).</summary>
    public double? Pe { get; init; }
    public IReadOnlyList<DividendPePoint> PeHistory { get; init; } = [];
    public double? Pb { get; init; }
    public double? PbPercentile { get; init; }
    public double? PbAverage { get; init; }
    public double? DividendYieldPct { get; init; }
    public double? DividendYieldPercentile { get; init; }
    public double? DividendYieldAverage { get; init; }
    /// <summary>Latest valuation date published by the sources.</summary>
    public DateTime? ValuationDate { get; init; }
    public string Source { get; init; } = "";
    public DateTime FetchedAt { get; init; }
    public bool IsFromCache { get; init; }

    public bool HasAny => Pe is not null || PeHistory.Count > 0 || Pb is not null || DividendYieldPct is not null;
}

/// <summary>On-disk cache of the six indices' valuation inputs.</summary>
public sealed record DividendValuationCache
{
    public IReadOnlyList<DividendValuationRaw> Items { get; init; } = [];
    public DateTime FetchedAt { get; init; }
}
