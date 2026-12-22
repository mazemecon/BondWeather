namespace BondWeather.Core.Models;

/// <summary>One daily price-to-earnings observation of an index (official CSI PE series).</summary>
public sealed record DividendPePoint(DateTime Date, double Pe);

/// <summary>One dated observation of a valuation indicator (PE, PB, dividend yield %, ROE %, ...).</summary>
public sealed record DividendMetricPoint(DateTime Date, double Value);

/// <summary>
/// Raw series bundle for one index as returned by a valuation source. Every series is
/// ascending by date and only contains positive finite values; missing files simply
/// leave the corresponding list empty (e.g. ROE is not published for every index).
/// </summary>
public sealed record DividendSeriesBundle
{
    public IReadOnlyList<DividendMetricPoint> PeSeries { get; init; } = [];
    public IReadOnlyList<DividendMetricPoint> PbSeries { get; init; } = [];
    /// <summary>Dividend yield in percent, e.g. 4.4935 means 4.4935%.</summary>
    public IReadOnlyList<DividendMetricPoint> DividendYieldSeries { get; init; } = [];
    /// <summary>Return on equity in percent per reporting period (quarterly).</summary>
    public IReadOnlyList<DividendMetricPoint> RoeSeries { get; init; } = [];
    public bool HasAny => PeSeries.Count > 0 || PbSeries.Count > 0
                          || DividendYieldSeries.Count > 0 || RoeSeries.Count > 0;
}

/// <summary>
/// Valuation snapshot parsed from FundDB (韭圈儿) index-valuation detail: PB and
/// dividend yield together with their 10-year percentiles. Kept for the legacy
/// FundDB client; the 红利 page now uses <see cref="DividendSeriesBundle"/> sources.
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
/// Raw valuation inputs cached per index: the PE / PB / dividend-yield / ROE series
/// from 易方达指数直通车 (or 数息路 for SPCLLHCP). Nothing derived (percentiles,
/// medians, spread, temperature) is stored here; <c>DividendValuationAnalytics</c>
/// computes all of it from the series.
/// </summary>
public sealed record DividendValuationRaw
{
    public required string IndexId { get; init; }
    public IReadOnlyList<DividendMetricPoint> PeSeries { get; init; } = [];
    public IReadOnlyList<DividendMetricPoint> PbSeries { get; init; } = [];
    public IReadOnlyList<DividendMetricPoint> DividendYieldSeries { get; init; } = [];
    public IReadOnlyList<DividendMetricPoint> RoeSeries { get; init; } = [];
    /// <summary>Latest valuation observation date across the PE / PB / dividend-yield series.</summary>
    public DateTime? ValuationDate { get; init; }
    public string Source { get; init; } = "";
    public DateTime FetchedAt { get; init; }
    public bool IsFromCache { get; init; }

    public bool HasAny => PeSeries.Count > 0 || PbSeries.Count > 0
                          || DividendYieldSeries.Count > 0 || RoeSeries.Count > 0;
}

/// <summary>On-disk cache of the six indices' valuation inputs.</summary>
public sealed record DividendValuationCache
{
    public IReadOnlyList<DividendValuationRaw> Items { get; init; } = [];
    public DateTime FetchedAt { get; init; }
}
