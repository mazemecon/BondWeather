using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

public sealed record BondThermometerComponent(
    string Key,
    double Weight,
    double EffectiveWeight,
    double Value,
    double HeatScore,
    double Percentile,
    double WindowMin,
    double WindowMedian,
    double WindowMax,
    int SampleCount);

public sealed record BondThermometerResult(
    DateTime AsOfDate,
    double? Score,
    IReadOnlyList<BondThermometerComponent> Components,
    int WindowYears)
{
    public bool HasScore => Score is not null;

    public BondThermometerComponent? Find(string key) => Components.FirstOrDefault(c => c.Key == key);
}

public sealed record EquityBondPoint(
    DateTime Date,
    double IndexClose,
    double Pe,
    double EarningsYieldPct,
    double BondYieldPct,
    double SpreadPct,
    double Ratio);

public sealed record EquityBondReport(
    DateTime AsOfDate,
    IReadOnlyList<EquityBondPoint> Points,
    double Pe,
    double EarningsYieldPct,
    double BondYieldPct,
    double SpreadPct,
    double Ratio,
    double? SpreadPercentile,
    double? RatioPercentile,
    double? WindowMinSpread,
    double? WindowMedianSpread,
    double? WindowMaxSpread,
    int WindowSampleCount,
    int WindowYears)
{
    public bool HasData => Points.Count > 0;
}

/// <summary>
/// Transparent valuation models for the bond market:
///  - 债市温度计: weighted percentile heat of the 10Y CGB yield level, the 10Y-1Y term
///    spread, the 5Y AAA MTN over treasury credit spread and the CSI 300 earnings-yield
///    to 10Y CGB yield ratio ("股债比价"), each ranked within a rolling 5-year window.
///    Lower yields / narrower spreads / a higher equity-bond ratio (equities cheaper
///    relative to bonds) mean bonds are richer (hotter).
///  - 股债性价比: earnings yield of the CSI 300 (1 / PE) minus the 10Y CGB yield
///    (equity risk premium) and their ratio, ranked within a selected window.
/// </summary>
public static class ValuationAnalytics
{
    public const int ThermometerWindowYears = 5;
    public const int DefaultEquityBondWindowYears = 10;
    public const int MinWindowSamples = 60;
    // Fixed weights of the bond thermometer (v1.15.0): 10Y yield 30%, term spread 20%,
    // credit spread 20%, equity-bond ratio 30%. They must sum to 1.
    public const double YieldLevelWeight = 0.30;
    public const double TermSpreadWeight = 0.20;
    public const double CreditSpreadWeight = 0.20;
    public const double EquityBondWeight = 0.30;

    private const int MaxStaleDaysForComponent = 10;
    private const int MaxYieldCarryForwardDays = 20;
    // A historical point needs a genuinely five-year look-back (tolerating
    // holidays) so that the chart uses the same rolling-window definition.
    private const int HistoryWindowToleranceDays = 20;

    /// <summary>Percentile rank of <paramref name="value"/> within <paramref name="values"/> (0-100, mid-rank on ties).</summary>
    public static double PercentileRank(IReadOnlyList<double> values, double value)
    {
        if (values.Count == 0) return double.NaN;
        var below = 0;
        var equal = 0;
        foreach (var item in values)
        {
            if (item < value - 1e-12) below++;
            else if (Math.Abs(item - value) <= 1e-12) equal++;
        }
        return (below + 0.5 * equal) / values.Count * 100.0;
    }

    public static ValuationZone ZoneForTemperature(double score) => score switch
    {
        < 20 => ValuationZone.Frozen,
        < 40 => ValuationZone.Cool,
        < 60 => ValuationZone.Neutral,
        < 80 => ValuationZone.Warm,
        _ => ValuationZone.Overheated,
    };

    public static EquityBondZone ZoneForEquityBond(double percentile) => percentile switch
    {
        >= 80 => EquityBondZone.EquityAttractive,
        >= 60 => EquityBondZone.EquityLean,
        >= 40 => EquityBondZone.Balanced,
        >= 20 => EquityBondZone.BondLean,
        _ => EquityBondZone.BondAttractive,
    };

    public static BondThermometerResult AnalyzeThermometer(
        IReadOnlyList<CurveYieldPoint> treasury10Y,
        IReadOnlyList<CurveYieldPoint> treasury1Y,
        IReadOnlyList<CurveYieldPoint> treasury5Y,
        IReadOnlyList<CurveYieldPoint> aaaMtn5Y,
        IReadOnlyList<EquityValuationPoint>? csi300 = null)
    {
        var y10 = NormalizeYields(treasury10Y);
        var y1 = NormalizeYields(treasury1Y);
        var y5 = NormalizeYields(treasury5Y);
        var aaa5 = NormalizeYields(aaaMtn5Y);
        if (y10.Count == 0)
            return new BondThermometerResult(default, null, [], ThermometerWindowYears);

        var asOfDate = y10[^1].Date;
        var windowStart = asOfDate.AddYears(-ThermometerWindowYears);
        var candidates = new List<(string Key, double Weight, double Heat, BondThermometerComponent Draft)>();

        var yieldLevel = BuildComponent(
            ValuationKeys.YieldLevel, YieldLevelWeight,
            y10.Select(p => (p.Date, p.YieldPct)).ToList(),
            asOfDate, windowStart, invert: true);
        if (yieldLevel is not null) candidates.Add((ValuationKeys.YieldLevel, YieldLevelWeight, yieldLevel.HeatScore, yieldLevel));

        var termSpread = BuildComponent(
            ValuationKeys.TermSpread, TermSpreadWeight,
            AlignSpread(y10, y1, (longEnd, shortEnd) => longEnd - shortEnd),
            asOfDate, windowStart, invert: true);
        if (termSpread is not null) candidates.Add((ValuationKeys.TermSpread, TermSpreadWeight, termSpread.HeatScore, termSpread));

        var creditSpread = BuildComponent(
            ValuationKeys.CreditSpread, CreditSpreadWeight,
            AlignSpread(aaa5, y5, (credit, treasury) => credit - treasury).Where(x => x.Value > 0).ToList(),
            asOfDate, windowStart, invert: true); // narrower credit spread = richer credit bonds = hotter
        if (creditSpread is not null) candidates.Add((ValuationKeys.CreditSpread, CreditSpreadWeight, creditSpread.HeatScore, creditSpread));

        var equityRatio = BuildComponent(
            ValuationKeys.EquityBondRatio, EquityBondWeight,
            BuildEquityBondRatioSeries(csi300, y10),
            asOfDate, windowStart, invert: false); // higher ratio = equities cheaper vs bonds = bonds pricier = hotter
        if (equityRatio is not null) candidates.Add((ValuationKeys.EquityBondRatio, EquityBondWeight, equityRatio.HeatScore, equityRatio));

        if (candidates.Count == 0)
            return new BondThermometerResult(asOfDate, null, [], ThermometerWindowYears);

        var weightSum = candidates.Sum(x => x.Weight);
        var components = new List<BondThermometerComponent>(candidates.Count);
        var score = 0.0;
        foreach (var (key, weight, heat, draft) in candidates)
        {
            var effective = weight / weightSum;
            components.Add(draft with { EffectiveWeight = effective });
            score += heat * effective;
        }
        return new BondThermometerResult(asOfDate, Math.Clamp(score, 0, 100), components, ThermometerWindowYears);
    }

    /// <summary>
    /// Daily history of the thermometer score using the exact live definition: every
    /// component is ranked inside its own rolling five-year window and weighted with
    /// the same fixed weights (renormalised when a component is unavailable that day).
    /// History starts only once all four components have a full five-year look-back.
    /// </summary>
    public static List<ThermometerHistoryPoint> AnalyzeThermometerHistory(
        IReadOnlyList<CurveYieldPoint> treasury10Y,
        IReadOnlyList<CurveYieldPoint> treasury1Y,
        IReadOnlyList<CurveYieldPoint> treasury5Y,
        IReadOnlyList<CurveYieldPoint> aaaMtn5Y,
        IReadOnlyList<EquityValuationPoint>? csi300 = null)
    {
        var y10 = NormalizeYields(treasury10Y);
        if (y10.Count == 0) return [];
        var y1 = NormalizeYields(treasury1Y);
        var y5 = NormalizeYields(treasury5Y);
        var aaa5 = NormalizeYields(aaaMtn5Y);

        var rolling = new Dictionary<string, List<RollingHeat>>
        {
            [ValuationKeys.YieldLevel] = BuildRollingHeat(y10.Select(p => (p.Date, p.YieldPct)).ToList(), invert: true),
            [ValuationKeys.TermSpread] = BuildRollingHeat(AlignSpread(y10, y1, (l, s) => l - s), invert: true),
            [ValuationKeys.CreditSpread] = BuildRollingHeat(
                AlignSpread(aaa5, y5, (c, t) => c - t).Where(x => x.Value > 0).ToList(), invert: true),
            [ValuationKeys.EquityBondRatio] = BuildRollingHeat(BuildEquityBondRatioSeries(csi300, y10), invert: false),
        };
        if (rolling.Values.Any(x => x.Count == 0)) return [];

        var keys = new (string Key, double Weight)[]
        {
            (ValuationKeys.YieldLevel, YieldLevelWeight),
            (ValuationKeys.TermSpread, TermSpreadWeight),
            (ValuationKeys.CreditSpread, CreditSpreadWeight),
            (ValuationKeys.EquityBondRatio, EquityBondWeight),
        };
        var history = new List<ThermometerHistoryPoint>();
        var started = false;
        foreach (var point in rolling[ValuationKeys.YieldLevel])
        {
            var sumWeight = 0.0;
            var weighted = 0.0;
            var missing = false;
            foreach (var (key, weight) in keys)
            {
                var latest = FindLatestAtOrBefore(rolling[key], point.Date);
                if (latest is null)
                {
                    missing = true;
                    if (started) continue; // inside the published history a gap is renormalised
                    break;
                }
                sumWeight += weight;
                weighted += latest.Heat * weight;
            }
            if (!started)
            {
                if (missing) continue;
                started = true;
            }
            if (sumWeight <= 0) continue;
            history.Add(new ThermometerHistoryPoint(point.Date, Math.Clamp(weighted / sumWeight, 0, 100)));
        }
        return history;
    }

    public static EquityBondReport AnalyzeEquityBond(
        IReadOnlyList<EquityValuationPoint> equity,
        IReadOnlyList<CurveYieldPoint> treasury10Y,
        int windowYears = DefaultEquityBondWindowYears)
    {
        var empty = new EquityBondReport(default, [], 0, 0, 0, 0, 0, null, null, null, null, null, 0, windowYears);
        var points = (equity ?? [])
            .Where(p => p.Close > 0 && p.Pe is > 0 and < 1000)
            .GroupBy(p => p.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(p => p.Date)
            .ToList();
        var yields = NormalizeYields(treasury10Y);
        if (points.Count == 0 || yields.Count == 0) return empty;

        var merged = new List<EquityBondPoint>();
        var yieldIndex = 0;
        var currentYield = 0.0;
        var currentYieldDate = default(DateTime);
        foreach (var point in points)
        {
            while (yieldIndex < yields.Count && yields[yieldIndex].Date <= point.Date)
            {
                currentYield = yields[yieldIndex].YieldPct;
                currentYieldDate = yields[yieldIndex].Date;
                yieldIndex++;
            }
            if (currentYield <= 0) continue;
            if ((point.Date - currentYieldDate).TotalDays > MaxYieldCarryForwardDays) continue;
            var pe = point.Pe!.Value;
            var earningsYield = 100.0 / pe;
            merged.Add(new EquityBondPoint(
                point.Date,
                point.Close,
                pe,
                earningsYield,
                currentYield,
                earningsYield - currentYield,
                earningsYield / currentYield));
        }
        if (merged.Count == 0) return empty;

        var latest = merged[^1];
        var windowStart = windowYears > 0 ? latest.Date.AddYears(-windowYears) : DateTime.MinValue;
        var window = merged.Where(x => x.Date >= windowStart).ToList();
        double? spreadPercentile = window.Count >= MinWindowSamples
            ? PercentileRank(window.Select(x => x.SpreadPct).ToList(), latest.SpreadPct)
            : null;
        double? ratioPercentile = window.Count >= MinWindowSamples
            ? PercentileRank(window.Select(x => x.Ratio).ToList(), latest.Ratio)
            : null;
        var sortedSpreads = window.Select(x => x.SpreadPct).OrderBy(x => x).ToList();
        return new EquityBondReport(
            latest.Date,
            merged,
            latest.Pe,
            latest.EarningsYieldPct,
            latest.BondYieldPct,
            latest.SpreadPct,
            latest.Ratio,
            spreadPercentile,
            ratioPercentile,
            sortedSpreads.Count > 0 ? sortedSpreads[0] : null,
            sortedSpreads.Count > 0 ? MedianSorted(sortedSpreads) : null,
            sortedSpreads.Count > 0 ? sortedSpreads[^1] : null,
            window.Count,
            windowYears);
    }

    private sealed record RollingHeat(DateTime Date, double Value, double Heat);

    /// <summary>
    /// 股债比价 series: CSI 300 earnings yield (100 / PE) divided by the 10Y CGB yield,
    /// aligned by date with the same carry-forward rule as the equity-bond report.
    /// </summary>
    private static List<(DateTime Date, double Value)> BuildEquityBondRatioSeries(
        IReadOnlyList<EquityValuationPoint>? equity, IReadOnlyList<CurveYieldPoint> yields)
    {
        var result = new List<(DateTime Date, double Value)>();
        if (equity is null || equity.Count == 0) return result;
        var points = equity
            .Where(p => p.Close > 0 && p.Pe is > 0 and < 1000)
            .GroupBy(p => p.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(p => p.Date)
            .ToList();
        if (points.Count == 0) return result;

        var yieldPoints = NormalizeYields(yields);
        var yieldIndex = 0;
        var currentYield = 0.0;
        var currentYieldDate = default(DateTime);
        foreach (var point in points)
        {
            while (yieldIndex < yieldPoints.Count && yieldPoints[yieldIndex].Date.Date <= point.Date.Date)
            {
                currentYield = yieldPoints[yieldIndex].YieldPct;
                currentYieldDate = yieldPoints[yieldIndex].Date.Date;
                yieldIndex++;
            }
            if (currentYield <= 0) continue;
            if ((point.Date.Date - currentYieldDate).TotalDays > MaxYieldCarryForwardDays) continue;
            result.Add((point.Date.Date, 100.0 / point.Pe!.Value / currentYield));
        }
        return result;
    }

    private static List<RollingHeat> BuildRollingHeat(
        IReadOnlyList<(DateTime Date, double Value)> series, bool invert)
    {
        var ordered = series
            .Where(x => !double.IsNaN(x.Value) && !double.IsInfinity(x.Value))
            .GroupBy(x => x.Date.Date)
            .Select(g => (Date: g.Key, Value: g.Last().Value))
            .OrderBy(x => x.Date)
            .ToList();
        var result = new List<RollingHeat>(ordered.Count);
        if (ordered.Count == 0) return result;

        var start = 0;
        for (var i = 0; i < ordered.Count; i++)
        {
            var date = ordered[i].Date;
            var windowStart = date.AddYears(-ThermometerWindowYears);
            while (start < i && ordered[start].Date < windowStart) start++;
            var count = i - start + 1;
            if (count < MinWindowSamples) continue;
            if (ordered[start].Date > windowStart.AddDays(HistoryWindowToleranceDays)) continue;
            var current = ordered[i].Value;
            var below = 0;
            var equal = 0;
            for (var j = start; j <= i; j++)
            {
                var value = ordered[j].Value;
                if (value < current - 1e-12) below++;
                else if (Math.Abs(value - current) <= 1e-12) equal++;
            }
            var percentile = (below + 0.5 * equal) / count * 100.0;
            var heat = Math.Clamp(invert ? 100.0 - percentile : percentile, 0, 100);
            result.Add(new RollingHeat(date, current, heat));
        }
        return result;
    }

    private static RollingHeat? FindLatestAtOrBefore(List<RollingHeat> points, DateTime date)
    {
        var lo = 0;
        var hi = points.Count - 1;
        var found = -1;
        while (lo <= hi)
        {
            var mid = (lo + hi) / 2;
            if (points[mid].Date <= date)
            {
                found = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        if (found < 0) return null;
        var point = points[found];
        return (date.Date - point.Date).TotalDays > MaxStaleDaysForComponent ? null : point;
    }

    private static BondThermometerComponent? BuildComponent(
        string key,
        double weight,
        IReadOnlyList<(DateTime Date, double Value)> series,
        DateTime asOfDate,
        DateTime windowStart,
        bool invert)
    {
        if (series.Count == 0) return null;
        var ordered = series
            .Where(x => x.Date.Date <= asOfDate && !double.IsNaN(x.Value) && !double.IsInfinity(x.Value))
            .OrderBy(x => x.Date)
            .ToList();
        if (ordered.Count == 0) return null;
        var latest = ordered[^1];
        if (latest.Date.Date < asOfDate.AddDays(-MaxStaleDaysForComponent)) return null;

        var window = ordered
            .Where(x => x.Date.Date >= windowStart)
            .Select(x => x.Value)
            .ToList();
        if (window.Count < MinWindowSamples) return null;

        var percentile = PercentileRank(window, latest.Value);
        var heat = Math.Clamp(invert ? 100.0 - percentile : percentile, 0, 100);
        var sorted = window.OrderBy(x => x).ToList();
        return new BondThermometerComponent(
            key,
            weight,
            weight,
            latest.Value,
            heat,
            percentile,
            sorted[0],
            MedianSorted(sorted),
            sorted[^1],
            sorted.Count);
    }

    private static List<(DateTime Date, double Value)> AlignSpread(
        IReadOnlyList<CurveYieldPoint> left,
        IReadOnlyList<CurveYieldPoint> right,
        Func<double, double, double> combine)
    {
        if (left.Count == 0 || right.Count == 0) return [];
        var rightByDate = right
            .GroupBy(p => p.Date.Date)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Date).Last().YieldPct);
        var result = new List<(DateTime Date, double Value)>();
        foreach (var point in left)
        {
            if (rightByDate.TryGetValue(point.Date.Date, out var other))
                result.Add((point.Date.Date, combine(point.YieldPct, other)));
        }
        return result;
    }

    private static List<CurveYieldPoint> NormalizeYields(IReadOnlyList<CurveYieldPoint>? points)
    {
        if (points is null || points.Count == 0) return [];
        return points
            .Where(p => p.YieldPct > 0 && p.YieldPct < 30 && !double.IsNaN(p.YieldPct))
            .GroupBy(p => p.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(p => p.Date)
            .ToList();
    }

    private static double MedianSorted(IReadOnlyList<double> sorted)
    {
        var count = sorted.Count;
        if (count == 0) return double.NaN;
        return count % 2 == 1
            ? sorted[count / 2]
            : (sorted[count / 2 - 1] + sorted[count / 2]) / 2.0;
    }
}
