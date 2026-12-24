namespace BondWeather.Core.Models;

/// <summary>One daily price-to-earnings observation of an index (official CSI PE series).</summary>
public sealed record DividendPePoint(DateTime Date, double Pe);

/// <summary>One dated observation of a valuation indicator (PE, PB, dividend yield %, ...).</summary>
public sealed record DividendMetricPoint(DateTime Date, double Value);

/// <summary>
/// Raw series bundle for one index as returned by a valuation source. Every series is
/// ascending by date and only contains positive finite values; missing files simply
/// leave the corresponding list empty.
/// </summary>
public sealed record DividendSeriesBundle
{
    public IReadOnlyList<DividendMetricPoint> PeSeries { get; init; } = [];
    public IReadOnlyList<DividendMetricPoint> PbSeries { get; init; } = [];
    /// <summary>Dividend yield in percent, e.g. 4.4935 means 4.4935%.</summary>
    public IReadOnlyList<DividendMetricPoint> DividendYieldSeries { get; init; } = [];
    /// <summary>Price-to-sales TTM (市销率 PS TTM) daily series.</summary>
    public IReadOnlyList<DividendMetricPoint> PsSeries { get; init; } = [];
    /// <summary>Price-to-cash-flow TTM (市现率 TTM) daily series, e.g. 5.02 means 5.02x.</summary>
    public IReadOnlyList<DividendMetricPoint> CashFlowSeries { get; init; } = [];
    /// <summary>Quarterly ROE report points (%), keyed by report date.</summary>
    public IReadOnlyList<DividendMetricPoint> RoeSeries { get; init; } = [];
    /// <summary>Quarterly net-profit YoY growth report points (%), keyed by report date.</summary>
    public IReadOnlyList<DividendMetricPoint> NetProfitGrowthSeries { get; init; } = [];
    public bool HasAny => PeSeries.Count > 0 || PbSeries.Count > 0
                          || DividendYieldSeries.Count > 0 || PsSeries.Count > 0
                          || CashFlowSeries.Count > 0 || RoeSeries.Count > 0
                          || NetProfitGrowthSeries.Count > 0;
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
/// Raw valuation inputs cached per index: the PE / PB / dividend-yield series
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
    public IReadOnlyList<DividendMetricPoint> PsSeries { get; init; } = [];
    /// <summary>Price-to-cash-flow TTM (市现率) series; the growth model derives its cash-flow yield proxy from it.</summary>
    public IReadOnlyList<DividendMetricPoint> CashFlowSeries { get; init; } = [];
    /// <summary>Quarterly ROE report points (%), used by the growth model.</summary>
    public IReadOnlyList<DividendMetricPoint> RoeSeries { get; init; } = [];
    /// <summary>Quarterly net-profit YoY growth report points (%), used by the growth model's PEG.</summary>
    public IReadOnlyList<DividendMetricPoint> NetProfitGrowthSeries { get; init; } = [];
    /// <summary>Latest valuation observation date across the PE / PB / dividend-yield series.</summary>
    public DateTime? ValuationDate { get; init; }
    public string Source { get; init; } = "";
    public DateTime FetchedAt { get; init; }
    public bool IsFromCache { get; init; }

    public bool HasAny => PeSeries.Count > 0 || PbSeries.Count > 0
                          || DividendYieldSeries.Count > 0 || PsSeries.Count > 0
                          || CashFlowSeries.Count > 0 || RoeSeries.Count > 0
                          || NetProfitGrowthSeries.Count > 0;
}

/// <summary>On-disk cache of the six indices' valuation inputs.</summary>
public sealed record DividendValuationCache
{
    public IReadOnlyList<DividendValuationRaw> Items { get; init; } = [];
    public DateTime FetchedAt { get; init; }
}
