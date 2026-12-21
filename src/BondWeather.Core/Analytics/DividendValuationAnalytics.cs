using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

/// <summary>One weighted indicator inside a dividend temperature score.</summary>
public sealed record DividendTemperatureComponent(
    string Key,
    string Name,
    double Weight,
    double? RawValue,
    double? Score,
    double NormalizedWeight,
    double? Contribution)
{
    public bool Available => Score is not null;
}

/// <summary>Derived valuation metrics and the temperature score of one dividend index.</summary>
public sealed record DividendValuationMetrics
{
    public required string IndexId { get; init; }

    public double? Pe { get; init; }
    public double? PePercentile { get; init; }
    public double? PeMedian { get; init; }
    public int PeSampleDays { get; init; }
    public DateTime? PeStartDate { get; init; }
    public DateTime? PeDate { get; init; }

    public double? Pb { get; init; }
    public double? PbPercentile { get; init; }
    public double? PbAverage { get; init; }

    public double? DividendYieldPct { get; init; }
    public double? DividendYieldPercentile { get; init; }
    public double? DividendYieldAverage { get; init; }

    /// <summary>Earnings yield (100 / PE) minus the 10-year government yield, in percentage points.</summary>
    public double? EquityBondSpreadPct { get; init; }
    public double? EquityBondSpreadPercentile { get; init; }

    public double? Ma250 { get; init; }
    /// <summary>Latest close versus the 250-trading-day average, in percent.</summary>
    public double? PriceToMa250Pct { get; init; }
    public DateTime? PriceDate { get; init; }
    public int PriceSampleDays { get; init; }

    public double? TenYearYieldPct { get; init; }
    public DateTime? TenYearYieldDate { get; init; }
    public DateTime? ValuationDate { get; init; }
    public string Source { get; init; } = "";

    /// <summary>0 (cold / cheap) to 100 (hot / expensive); null when too few indicators are available.</summary>
    public double? Temperature { get; init; }
    /// <summary>Sum of the base weights of the available indicators (0-100).</summary>
    public double AvailableWeight { get; init; }
    public string ZoneKey { get; init; } = DividendValuationAnalytics.ZoneUnavailable;
    public string ZoneLabel { get; init; } = DividendValuationAnalytics.ZoneUnavailableLabel;
    public IReadOnlyList<DividendTemperatureComponent> Components { get; init; } = [];
}

/// <summary>Temperature of one index as shown in the thermometer's index list.</summary>
public sealed record DividendIndexTemperature(
    string IndexId,
    double? Temperature,
    string ZoneKey,
    string ZoneLabel,
    double AvailableWeight);

/// <summary>
/// One indicator's share in the composite 红利温度计: base weight, effective
/// weight after renormalisation across the included indices (sums to 100 across
/// indicators), the weighted heat score (0-100) and its contribution in degrees.
/// </summary>
public sealed record DividendCompositeComponent(
    string Key,
    string Name,
    double BaseWeight,
    double EffectiveWeight,
    double? Score,
    double? Contribution);

/// <summary>Composite 红利温度计 across the indices that have enough valuation data.</summary>
public sealed record DividendTemperatureSummary(
    double? Score,
    string ZoneKey,
    string ZoneLabel,
    int IncludedCount,
    int TotalCount,
    double IncludedWeight,
    IReadOnlyList<DividendIndexTemperature> Indexes,
    IReadOnlyList<DividendCompositeComponent> Components)
{
    public static DividendTemperatureSummary Empty { get; } =
        new(null, DividendValuationAnalytics.ZoneUnavailable, DividendValuationAnalytics.ZoneUnavailableLabel,
            0, 0, 0, [], []);
}

/// <summary>
/// Valuation and temperature maths for the 红利 page. Every indicator is mapped to
/// a 0-100 "heat" score (higher = more expensive / hotter); the index temperature
/// is the base-weight average of the available indicators (weights renormalised),
/// and the composite 红利温度计 averages the index temperatures weighted by how
/// much data each index has.
///
/// Base weights (sum = 100):
///   估值位置 (PE 10-year percentile)          25
///   股息率 (inverse of its 10-year percentile)  20
///   股债利差 (inverse of its 10-year percentile) 20
///   年线偏离率 (close vs MA250, ±20% full scale) 15
///   PE (deviation from its 10-year median, ±30%) 10
///   PB (10-year percentile)                     10
/// An index needs indicators worth at least 40 points of weight to receive a
/// temperature; otherwise it is reported as "数据不足".
/// </summary>
public static class DividendValuationAnalytics
{
    public const string ZoneUnavailable = "na";
    public const string ZoneUnavailableLabel = "数据不足";

    public const double WeightValuationPosition = 25;
    public const double WeightDividendYield = 20;
    public const double WeightSpread = 20;
    public const double WeightPe = 10;
    public const double WeightPb = 10;
    public const double WeightMaDeviation = 15;

    public const double PeScale = 0.30;      // ±30% from the median PE spans the whole 0-100 scale
    public const double MaScalePct = 20;     // ±20% from the 250-day average spans the whole 0-100 scale
    public const int PePercentileYears = 10;
    public const int MaWindow = 250;
    public const int MaMinimumSample = 20;
    public const double MinimumWeightForTemperature = 40;

    /// <summary>Build the derived metrics and temperature of one index.</summary>
    public static DividendValuationMetrics Evaluate(
        DividendIndexInfo info,
        DividendValuationRaw? raw,
        IReadOnlyList<DividendIndexPoint> prices,
        IReadOnlyList<GovernmentYieldPoint> yields)
    {
        // ---- PE history (official CSI series) ----
        var peHistory = (raw?.PeHistory ?? [])
            .Where(x => x.Pe > 0 && !double.IsNaN(x.Pe) && !double.IsInfinity(x.Pe))
            .OrderBy(x => x.Date)
            .ToList();
        var pe = peHistory.Count > 0 ? peHistory[^1].Pe : raw?.Pe;
        DateTime? peDate = peHistory.Count > 0 ? peHistory[^1].Date.Date : null;
        if (peDate is null && pe is not null && raw?.ValuationDate is { } rawDate) peDate = rawDate.Date;

        double? pePercentile = null, peMedian = null;
        var peSamples = 0;
        DateTime? peStart = null;
        List<DividendPePoint> peWindow = [];
        if (pe is not null && peDate is not null && peHistory.Count > 0)
        {
            var windowStart = peDate.Value.AddYears(-PePercentileYears);
            peWindow = peHistory.Where(x => x.Date >= windowStart).ToList();
            if (peWindow.Count == 0) peWindow = peHistory.ToList();
            var values = peWindow.Select(x => x.Pe).ToList();
            peSamples = values.Count;
            peStart = peWindow[0].Date;
            pePercentile = PercentileOf(values, pe.Value);
            peMedian = Median(values);
        }

        // ---- Equity-bond spread: earnings yield (100 / PE) minus the 10-year yield ----
        double? spread = null, spreadPercentile = null, tenYearYield = null;
        DateTime? tenYearDate = null;
        var yieldSeries = (yields ?? [])
            .Where(x => x.YieldPct > 0 && !double.IsNaN(x.YieldPct))
            .OrderBy(x => x.Date)
            .ToList();
        if (pe is not null && peDate is not null && yieldSeries.Count > 0)
        {
            var (latestYield, latestYieldDate) = YieldAsOf(yieldSeries, peDate.Value);
            tenYearYield = latestYield;
            tenYearDate = latestYieldDate;
            if (latestYield is not null)
            {
                spread = 100.0 / pe.Value - latestYield.Value;
                var spreads = new List<double>(peWindow.Count);
                var yi = 0;
                double? runningYield = null;
                foreach (var point in peWindow)
                {
                    while (yi < yieldSeries.Count && yieldSeries[yi].Date.Date <= point.Date.Date)
                    {
                        runningYield = yieldSeries[yi].YieldPct;
                        yi++;
                    }
                    if (runningYield is not null) spreads.Add(100.0 / point.Pe - runningYield.Value);
                }
                if (spreads.Count > 0) spreadPercentile = PercentileOf(spreads, spread.Value);
            }
        }

        // ---- Close versus its 250-day average ----
        double? ma250 = null, maDeviation = null;
        DateTime? priceDate = null;
        var priceSamples = 0;
        var normalizedPrices = DividendAnalytics.Normalize(prices ?? []);
        if (normalizedPrices.Count > 0)
        {
            priceSamples = normalizedPrices.Count;
            priceDate = normalizedPrices[^1].Date.Date;
            if (normalizedPrices.Count >= MaMinimumSample)
            {
                var window = normalizedPrices.Skip(Math.Max(0, normalizedPrices.Count - MaWindow)).ToList();
                ma250 = window.Average(x => x.Close);
                if (ma250 > 0) maDeviation = (normalizedPrices[^1].Close / ma250.Value - 1) * 100;
                else ma250 = null;
            }
        }

        // ---- PB / dividend yield (FundDB snapshot) ----
        var pb = raw?.Pb;
        var pbPercentile = pb is not null ? raw?.PbPercentile : null;
        var dividendYield = raw?.DividendYieldPct;
        var dividendYieldPercentile = dividendYield is not null ? raw?.DividendYieldPercentile : null;

        // Valuation date reflects the valuation sources only (PE history / FundDB snapshot),
        // not the price series, so it never runs ahead of the published fundamentals.
        var valuationDate = MaxDate(peDate, raw?.ValuationDate);

        // ---- Temperature ----
        var candidates = new List<(string Key, string Name, double Weight, double? Raw, double? Score)>
        {
            ("valuation_position", "估值位置", WeightValuationPosition, pePercentile, pePercentile),
            ("dividend_yield", "股息率", WeightDividendYield,
                dividendYieldPercentile,
                dividendYieldPercentile is null ? null : 100 - dividendYieldPercentile),
            ("spread", "股债利差", WeightSpread,
                spreadPercentile,
                spreadPercentile is null ? null : 100 - spreadPercentile),
            ("ma_deviation", "年线偏离率", WeightMaDeviation,
                maDeviation,
                maDeviation is null ? null : LinearScore(maDeviation.Value, MaScalePct)),
            ("pe", "PE", WeightPe,
                pe is not null && peMedian is > 0 ? (pe.Value / peMedian.Value - 1) * 100 : null,
                pe is not null && peMedian is > 0 ? LinearScore((pe.Value / peMedian.Value - 1) * 100, PeScale * 100) : null),
            ("pb", "PB", WeightPb, pbPercentile, pbPercentile),
        };
        var available = candidates.Where(c => c.Score is not null).ToList();
        var availableWeight = available.Sum(c => c.Weight);
        double? temperature = null;
        var components = new List<DividendTemperatureComponent>(candidates.Count);
        if (availableWeight >= MinimumWeightForTemperature - 1e-9)
        {
            double sum = 0;
            foreach (var c in candidates)
            {
                if (c.Score is null)
                {
                    components.Add(new DividendTemperatureComponent(c.Key, c.Name, c.Weight, c.Raw, null, 0, null));
                    continue;
                }
                var normalized = c.Weight / availableWeight;
                var contribution = normalized * c.Score.Value;
                sum += contribution;
                components.Add(new DividendTemperatureComponent(c.Key, c.Name, c.Weight, c.Raw, c.Score,
                    normalized, contribution));
            }
            temperature = Math.Clamp(sum, 0, 100);
        }
        else
        {
            foreach (var c in candidates)
                components.Add(new DividendTemperatureComponent(c.Key, c.Name, c.Weight, c.Raw, c.Score, 0, null));
        }

        var zoneKey = ZoneKeyFor(temperature);
        return new DividendValuationMetrics
        {
            IndexId = info.Id,
            Pe = pe,
            PePercentile = pePercentile,
            PeMedian = peMedian,
            PeSampleDays = peSamples,
            PeStartDate = peStart,
            PeDate = peDate,
            Pb = pb,
            PbPercentile = pbPercentile,
            PbAverage = raw?.PbAverage,
            DividendYieldPct = dividendYield,
            DividendYieldPercentile = dividendYieldPercentile,
            DividendYieldAverage = raw?.DividendYieldAverage,
            EquityBondSpreadPct = spread,
            EquityBondSpreadPercentile = spreadPercentile,
            Ma250 = ma250,
            PriceToMa250Pct = maDeviation,
            PriceDate = priceDate,
            PriceSampleDays = priceSamples,
            TenYearYieldPct = tenYearYield,
            TenYearYieldDate = tenYearDate,
            ValuationDate = valuationDate,
            Source = raw?.Source ?? "",
            Temperature = temperature,
            AvailableWeight = availableWeight,
            ZoneKey = zoneKey,
            ZoneLabel = ZoneLabelFor(zoneKey),
            Components = components,
        };
    }

    /// <summary>Average the index temperatures, weighting each index by its available indicator weight.</summary>
    public static DividendTemperatureSummary Summarize(IReadOnlyList<DividendValuationMetrics> metrics)
    {
        if (metrics.Count == 0) return DividendTemperatureSummary.Empty;
        var rows = new List<DividendIndexTemperature>(metrics.Count);
        var included = new List<DividendValuationMetrics>();
        double weight = 0;
        foreach (var m in metrics)
        {
            rows.Add(new DividendIndexTemperature(m.IndexId, m.Temperature, m.ZoneKey, m.ZoneLabel, m.AvailableWeight));
            if (m.Temperature is null) continue;
            included.Add(m);
            weight += m.AvailableWeight;
        }

        double? score = null;
        var components = new List<DividendCompositeComponent>();
        if (weight > 0)
        {
            double weighted = 0;
            foreach (var m in included) weighted += m.Temperature!.Value * m.AvailableWeight;
            score = Math.Clamp(weighted / weight, 0, 100);

            foreach (var (key, name, baseWeight) in ComponentCatalog)
            {
                double effective = 0, contribution = 0;
                foreach (var m in included)
                {
                    var comp = m.Components.FirstOrDefault(c => c.Key == key);
                    if (comp is null || !comp.Available) continue;
                    var alpha = m.AvailableWeight / weight;       // this index's share of the composite
                    effective += alpha * comp.NormalizedWeight;
                    contribution += alpha * comp.NormalizedWeight * comp.Score!.Value;
                }
                components.Add(new DividendCompositeComponent(
                    key, name, baseWeight, effective * 100,
                    effective > 0 ? contribution / effective : null,
                    effective > 0 ? contribution : null));
            }
        }

        var zoneKey = ZoneKeyFor(score);
        return new DividendTemperatureSummary(score, zoneKey, ZoneLabelFor(zoneKey),
            included.Count, metrics.Count, weight, rows, components);
    }

    /// <summary>Indicator keys, display names and base weights (millesimal points, sum = 100).</summary>
    public static readonly IReadOnlyList<(string Key, string Name, double Weight)> ComponentCatalog =
    [
        ("valuation_position", "估值位置", WeightValuationPosition),
        ("dividend_yield", "股息率", WeightDividendYield),
        ("spread", "股债利差", WeightSpread),
        ("ma_deviation", "年线偏离率", WeightMaDeviation),
        ("pe", "PE", WeightPe),
        ("pb", "PB", WeightPb),
    ];

    /// <summary>Share of observations at or below <paramref name="current"/>, in percent (0-100).</summary>
    public static double? PercentileOf(IReadOnlyList<double> values, double current)
    {
        if (values.Count == 0) return null;
        var count = 0;
        foreach (var value in values)
            if (value <= current + 1e-12) count++;
        return count * 100.0 / values.Count;
    }

    public static double? Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return null;
        var sorted = values.OrderBy(x => x).ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }

    public static string ZoneKeyFor(double? temperature)
    {
        if (temperature is null || double.IsNaN(temperature.Value)) return ZoneUnavailable;
        var t = Math.Clamp(temperature.Value, 0, 100);
        if (t < 20) return "ice";
        if (t < 40) return "cold";
        if (t < 60) return "neutral";
        if (t < 80) return "warm";
        return "hot";
    }

    public static string ZoneLabelFor(string zoneKey) => zoneKey switch
    {
        "ice" => "冰点 · 极度低估",
        "cold" => "偏冷 · 低估",
        "neutral" => "中性",
        "warm" => "偏热 · 高估",
        "hot" => "过热 · 极度高估",
        _ => ZoneUnavailableLabel,
    };

    /// <summary>Map a signed deviation (percent) to 0-100, centred at 50, clamped at ±scale.</summary>
    public static double LinearScore(double deviationPct, double scalePct) =>
        Math.Clamp(50 + deviationPct / scalePct * 50, 0, 100);

    /// <summary>Find the latest yield on or before <paramref name="date"/> (series must be ascending).</summary>
    private static (double? Yield, DateTime? Date) YieldAsOf(IReadOnlyList<GovernmentYieldPoint> ascending, DateTime date)
    {
        double? value = null;
        DateTime? found = null;
        foreach (var point in ascending)
        {
            if (point.Date.Date > date.Date) break;
            value = point.YieldPct;
            found = point.Date.Date;
        }
        return (value, found);
    }

    private static DateTime? MaxDate(params DateTime?[] dates)
    {
        DateTime? max = null;
        foreach (var d in dates)
            if (d is not null && (max is null || d.Value > max.Value)) max = d.Value;
        return max;
    }
}
