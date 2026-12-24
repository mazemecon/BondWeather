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

/// <summary>
/// Derived statistics of one valuation indicator: latest value, percentile and
/// median inside the trailing 10-year window (or all available history when
/// shorter), the sample count and the full history used for the curve chart.
/// </summary>
public sealed record DividendIndicatorStats
{
    public static DividendIndicatorStats Empty { get; } = new();

    public double? Value { get; init; }
    /// <summary>Share of window observations at or below <see cref="Value"/>, 0-100.</summary>
    public double? Percentile { get; init; }
    public double? Median { get; init; }
    public double? WindowMin { get; init; }
    public double? WindowMax { get; init; }
    /// <summary>Number of observations in the percentile window.</summary>
    public int SampleCount { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? Date { get; init; }
    /// <summary>Full available history (ascending) for the indicator's curve chart.</summary>
    public IReadOnlyList<DividendMetricPoint> Series { get; init; } = [];

    public bool HasValue => Value is not null;
    public bool HasPercentile => Percentile is not null;

    /// <summary>Window description, e.g. "10年", "近5.1年", "近1.7年" or "近3个月".</summary>
    public string PeriodLabel => DividendValuationAnalytics.WindowLabel(StartDate, Date);
}

/// <summary>Derived valuation metrics and the temperature score of one index.</summary>
public sealed record DividendValuationMetrics
{
    public required string IndexId { get; init; }

    /// <summary>PE(TTM): daily series.</summary>
    public DividendIndicatorStats PeStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>PB(LF): daily series.</summary>
    public DividendIndicatorStats PbStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Dividend yield in percent: daily series.</summary>
    public DividendIndicatorStats DividendYieldStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Equity-bond spread (100 / PE minus the 10-year government yield), daily.</summary>
    public DividendIndicatorStats SpreadStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Deviation of the close from its 250-day moving average, in percent.</summary>
    public DividendIndicatorStats MaDeviationStats { get; init; } = DividendIndicatorStats.Empty;

    // ---- Growth-model indicators (v1.28.0; empty on the dividend page) ----
    /// <summary>Price-to-sales TTM (PS) daily series.</summary>
    public DividendIndicatorStats PsStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Quarterly ROE report points (%).</summary>
    public DividendIndicatorStats RoeStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Equity risk premium: earnings yield (100 / PE) minus the 10-year government yield (%).</summary>
    public DividendIndicatorStats ErpStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Cash-flow yield proxy for free cash flow: 100 / price-to-cash-flow TTM (%).</summary>
    public DividendIndicatorStats FcfStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Index close level (历史点位) daily series.</summary>
    public DividendIndicatorStats HistoricalLevelStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>Growth ratio: 中证红利 (000922) close divided by this index's close.</summary>
    public DividendIndicatorStats GrowthRatioStats { get; init; } = DividendIndicatorStats.Empty;
    /// <summary>PEG: PE(TTM) divided by the latest positive net-profit YoY growth (%).</summary>
    public DividendIndicatorStats PegStats { get; init; } = DividendIndicatorStats.Empty;

    public double? Ma250 { get; init; }
    public int PriceSampleDays { get; init; }

    public double? TenYearYieldPct { get; init; }
    public DateTime? TenYearYieldDate { get; init; }
    public DateTime? ValuationDate { get; init; }
    public string Source { get; init; } = "";

    /// <summary>0 (cold / cheap) to 100 (hot / expensive); null when too few indicators are available.</summary>
    public double? Temperature { get; init; }
    /// <summary>
    /// Daily history of <see cref="Temperature"/>: each point is rebuilt from the data
    /// available on that day (rolling 10-year percentile / median).
    /// </summary>
    public IReadOnlyList<DividendMetricPoint> TemperatureHistory { get; init; } = [];
    /// <summary>
    /// Sum of the base weights of the available indicators (0-100). Indicators with no
    /// data are dropped from the index temperature and the remaining weights are
    /// renormalised; the same weight carries through to the composite temperature.
    /// </summary>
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
    double AvailableWeight)
{
    /// <summary>Daily history of this index's temperature (ascending).</summary>
    public IReadOnlyList<DividendMetricPoint> History { get; init; } = [];
}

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
/// Indicators and direction (v1.24.0; ROE removed):
///   估值位置 (PE 10-year percentile)      heat = percentile
///   股息率 (10-year percentile)           heat = 100 - percentile
///   股债利差 (10-year percentile)         heat = 100 - percentile
///   年线偏离率 (close vs MA250, ±20%)     heat = LinearScore(deviation, 20)
///   PE (deviation from the 10-year median) heat = LinearScore(dev, 30)
///   PB (10-year percentile)               heat = percentile
///
/// Base weights (sum = 100):
///   估值位置 5, 股息率 25, 股债利差 20, 年线偏离率 5, PE 25, PB 20
/// An index needs indicators worth at least 40 points of weight to receive a
/// temperature; otherwise it is reported as "数据不足".
/// </summary>
public static class DividendValuationAnalytics
{
    public const string ZoneUnavailable = "na";
    public const string ZoneUnavailableLabel = "数据不足";

    public const double WeightValuationPosition = 5;
    public const double WeightDividendYield = 25;
    public const double WeightSpread = 20;
    public const double WeightMaDeviation = 5;
    public const double WeightPe = 25;
    public const double WeightPb = 20;

    public const double PeScale = 0.30;      // ±30% from the median PE spans the whole 0-100 scale
    public const double MaScalePct = 20;     // ±20% from the 250-day average spans the whole 0-100 scale
    public const int PercentileYears = 10;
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
        // ---- PE / PB / dividend yield series ----
        var peSeries = NormalizeSeries(raw?.PeSeries, allowNegative: false);
        var pbSeries = NormalizeSeries(raw?.PbSeries, allowNegative: false);
        var dySeries = NormalizeSeries(raw?.DividendYieldSeries, allowNegative: false);

        var pe = ComputeStats(peSeries, allowNegative: false);
        var pb = ComputeStats(pbSeries, allowNegative: false);
        var dy = ComputeStats(dySeries, allowNegative: false);

        // ---- Equity-bond spread: earnings yield (100 / PE) minus the 10-year yield ----
        var yieldSeries = (yields ?? [])
            .Where(x => x.YieldPct > 0 && !double.IsNaN(x.YieldPct) && !double.IsInfinity(x.YieldPct))
            .OrderBy(x => x.Date)
            .ToList();
        double? tenYearYield = null;
        DateTime? tenYearDate = null;
        var spreadSeries = new List<DividendMetricPoint>();
        if (peSeries.Count > 0 && yieldSeries.Count > 0)
        {
            var yi = 0;
            double? runningYield = null;
            foreach (var point in peSeries)
            {
                while (yi < yieldSeries.Count && yieldSeries[yi].Date.Date <= point.Date.Date)
                {
                    runningYield = yieldSeries[yi].YieldPct;
                    yi++;
                }
                if (runningYield is not null) spreadSeries.Add(new DividendMetricPoint(point.Date, 100.0 / point.Value - runningYield.Value));
            }
            var lastPe = peSeries[^1];
            var (latestYield, latestYieldDate) = YieldAsOf(yieldSeries, lastPe.Date);
            tenYearYield = latestYield;
            tenYearDate = latestYieldDate;
        }
        var spread = spreadSeries.Count > 0
            ? ComputeStats(spreadSeries, allowNegative: true)
            : DividendIndicatorStats.Empty;

        // ---- Close versus its 250-day average ----
        double? ma250 = null, maDeviation = null;
        DateTime? priceDate = null;
        var priceSamples = 0;
        var maSeries = new List<DividendMetricPoint>();
        var normalizedPrices = DividendAnalytics.Normalize(prices ?? []);
        if (normalizedPrices.Count > 0)
        {
            priceSamples = normalizedPrices.Count;
            priceDate = normalizedPrices[^1].Date.Date;
            if (normalizedPrices.Count >= MaWindow)
            {
                double sum = 0;
                for (var i = 0; i < normalizedPrices.Count; i++)
                {
                    sum += normalizedPrices[i].Close;
                    if (i >= MaWindow) sum -= normalizedPrices[i - MaWindow].Close;
                    if (i < MaWindow - 1) continue;
                    var ma = sum / MaWindow;
                    if (ma > 0)
                        maSeries.Add(new DividendMetricPoint(normalizedPrices[i].Date.Date,
                            (normalizedPrices[i].Close / ma - 1) * 100));
                }
                if (maSeries.Count > 0)
                {
                    ma250 = sum / MaWindow;
                    maDeviation = maSeries[^1].Value;
                }
            }
            else if (normalizedPrices.Count >= MaMinimumSample)
            {
                var avg = normalizedPrices.Average(x => x.Close);
                if (avg > 0)
                {
                    ma250 = avg;
                    maDeviation = (normalizedPrices[^1].Close / avg - 1) * 100;
                    maSeries.Add(new DividendMetricPoint(priceDate.Value, maDeviation.Value));
                }
            }
        }
        var maStats = maSeries.Count > 0
            ? ComputeStats(maSeries, allowNegative: true)
            : DividendIndicatorStats.Empty;

        // Valuation date reflects the valuation series only (PE / PB / dividend yield),
        // not the price series, so it never runs ahead of the daily fundamentals.
        var valuationDate = MaxDate(pe.Date, pb.Date, dy.Date, raw?.ValuationDate);

        // Daily history of the index temperature, rebuilt from the data available on each day.
        var temperatureHistory = BuildTemperatureHistory(peSeries, pbSeries, dySeries, spreadSeries, maSeries);

        // ---- Temperature ----
        var peDeviation = pe.Value is not null && pe.Median is > 0 ? (pe.Value.Value / pe.Median.Value - 1) * 100 : (double?)null;
        var candidates = new List<(string Key, string Name, double Weight, double? Raw, double? Score)>
        {
            ("valuation_position", "估值位置", WeightValuationPosition, pe.Percentile, pe.Percentile),
            ("dividend_yield", "股息率", WeightDividendYield,
                dy.Percentile,
                dy.Percentile is null ? null : 100 - dy.Percentile),
            ("spread", "股债利差", WeightSpread,
                spread.Percentile,
                spread.Percentile is null ? null : 100 - spread.Percentile),
            ("ma_deviation", "年线偏离率", WeightMaDeviation,
                maDeviation,
                maDeviation is null ? null : LinearScore(maDeviation.Value, MaScalePct)),
            ("pe", "PE", WeightPe,
                peDeviation,
                peDeviation is null ? null : LinearScore(peDeviation.Value, PeScale * 100)),
            ("pb", "PB", WeightPb, pb.Percentile, pb.Percentile),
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
            PeStats = pe,
            PbStats = pb,
            DividendYieldStats = dy,
            SpreadStats = spread,
            MaDeviationStats = maStats,
            Ma250 = ma250,
            PriceSampleDays = priceSamples,
            TenYearYieldPct = tenYearYield,
            TenYearYieldDate = tenYearDate,
            ValuationDate = valuationDate,
            Source = raw?.Source ?? "",
            Temperature = temperature,
            TemperatureHistory = temperatureHistory,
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
            rows.Add(new DividendIndexTemperature(m.IndexId, m.Temperature, m.ZoneKey, m.ZoneLabel, m.AvailableWeight)
            {
                History = m.TemperatureHistory,
            });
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

    /// <summary>
    /// Indicator keys, display names and base weights (millesimal points, sum = 100),
    /// ordered by descending weight (ties keep the model order) so the card grid and
    /// thermometer read left-to-right / top-to-bottom from the heaviest weight.
    /// </summary>
    public static readonly IReadOnlyList<(string Key, string Name, double Weight)> ComponentCatalog =
    [
        ("dividend_yield", "股息率", WeightDividendYield),
        ("pe", "PE", WeightPe),
        ("spread", "股债利差", WeightSpread),
        ("pb", "PB", WeightPb),
        ("valuation_position", "估值位置", WeightValuationPosition),
        ("ma_deviation", "年线偏离率", WeightMaDeviation),
    ];

    /// <summary>
    /// Daily history of the composite 红利温度计: every timeline date on which at least
    /// one included index has a temperature point; each date averages the latest
    /// temperature of every included index at or before that date, weighted by the
    /// index's available indicator weight (the same weighting as <see cref="Summarize"/>).
    /// The last point equals the current composite temperature.
    /// </summary>
    public static List<DividendMetricPoint> BuildCompositeHistory(IReadOnlyList<DividendValuationMetrics> metrics)
    {
        var sources = (metrics ?? [])
            .Where(m => m.Temperature is not null && m.AvailableWeight > 0 && m.TemperatureHistory.Count > 0)
            .ToList();
        if (sources.Count == 0) return [];
        var dates = new SortedSet<DateTime>();
        foreach (var m in sources)
            foreach (var point in m.TemperatureHistory) dates.Add(point.Date.Date);

        var cursor = new int[sources.Count];
        var latest = new double?[sources.Count];
        var history = new List<DividendMetricPoint>(dates.Count);
        foreach (var date in dates)
        {
            double weight = 0, weighted = 0;
            for (var i = 0; i < sources.Count; i++)
            {
                var points = sources[i].TemperatureHistory;
                while (cursor[i] < points.Count && points[cursor[i]].Date.Date <= date)
                {
                    latest[i] = points[cursor[i]].Value;
                    cursor[i]++;
                }
                if (latest[i] is not { } value) continue;
                weight += sources[i].AvailableWeight;
                weighted += value * sources[i].AvailableWeight;
            }
            if (weight > 0) history.Add(new DividendMetricPoint(date, Math.Clamp(weighted / weight, 0, 100)));
        }
        return history;
    }

    /// <summary>Human-readable percentile window, e.g. "10年", "近5.1年" or "近3个月".</summary>
    public static string WindowLabel(DateTime? start, DateTime? end)
    {
        if (start is null || end is null) return "历史";
        var years = (end.Value - start.Value).TotalDays / 365.25;
        if (years >= PercentileYears - 0.6) return "10年";
        if (years >= 0.9) return $"近{years:0.#}年";
        var months = Math.Max(1, (int)Math.Round(years * 12, MidpointRounding.AwayFromZero));
        return $"近{months}个月";
    }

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

    /// <summary>Ascending, one point per calendar day, filtered to positive finite values.</summary>
    internal static List<DividendMetricPoint> NormalizeSeries(
        IReadOnlyList<DividendMetricPoint>? input,
        bool allowNegative)
    {
        if (input is null || input.Count == 0) return [];
        var byDate = new Dictionary<DateTime, double>(input.Count);
        foreach (var p in input)
        {
            if (double.IsNaN(p.Value) || double.IsInfinity(p.Value)) continue;
            if (!allowNegative && p.Value <= 0) continue;
            byDate[p.Date.Date] = p.Value;
        }
        return byDate.OrderBy(x => x.Key).Select(x => new DividendMetricPoint(x.Key, x.Value)).ToList();
    }

    /// <summary>
    /// Snapshot of a trailing 10-year window at one timeline date: latest value on or
    /// before that date, its percentile / median inside the window ending at that value's
    /// own date (so the last timeline point reproduces <see cref="ComputeStats"/> exactly).
    /// </summary>
    internal readonly record struct WindowSnapshot(double? Value, double? Percentile, double? Median, int Count)
    {
        public static readonly WindowSnapshot Empty = new(null, null, null, 0);
    }

    /// <summary>
    /// Maintains the trailing 10-year window of one daily / periodic series while the
    /// query date moves forward. Percentile and median are served by a Fenwick tree over
    /// coordinate-compressed values (O(log n) per update and query).
    /// </summary>
    internal sealed class RollingWindowStats
    {
        private readonly List<DividendMetricPoint> _series;
        private readonly double[] _coords;
        private readonly int[] _ranks;
        private readonly int[] _tree;
        private int _left, _right;

        public RollingWindowStats(List<DividendMetricPoint> series)
        {
            _series = series;
            _coords = series.Select(p => p.Value).Distinct().OrderBy(v => v).ToArray();
            _ranks = new int[series.Count];
            for (var i = 0; i < series.Count; i++)
                _ranks[i] = Array.BinarySearch(_coords, series[i].Value) + 1;
            _tree = new int[_coords.Length + 1];
        }

        public WindowSnapshot Advance(DateTime date)
        {
            var day = date.Date;
            while (_right < _series.Count && _series[_right].Date.Date <= day)
            {
                Add(_ranks[_right], 1);
                _right++;
            }
            if (_right == 0) return WindowSnapshot.Empty;
            var current = _series[_right - 1];
            var windowStart = current.Date.Date.AddYears(-PercentileYears);
            while (_left < _right && _series[_left].Date.Date < windowStart)
            {
                Add(_ranks[_left], -1);
                _left++;
            }
            var count = _right - _left;
            if (count <= 0 || current.Date.Date < windowStart) return WindowSnapshot.Empty;
            var countLe = PrefixSum(_ranks[_right - 1]);
            double? percentile = count >= 2 ? countLe * 100.0 / count : null;
            double median = count % 2 == 1
                ? _coords[Kth(count / 2 + 1) - 1]
                : (_coords[Kth(count / 2) - 1] + _coords[Kth(count / 2 + 1) - 1]) / 2.0;
            return new WindowSnapshot(current.Value, percentile, median, count);
        }

        private void Add(int index, int delta)
        {
            for (var i = index; i < _tree.Length; i += i & -i) _tree[i] += delta;
        }

        private int PrefixSum(int index)
        {
            var sum = 0;
            for (var i = index; i > 0; i -= i & -i) sum += _tree[i];
            return sum;
        }

        /// <summary>Smallest coordinate index whose prefix count is at least <paramref name="k"/> (1-based).</summary>
        private int Kth(int k)
        {
            var index = 0;
            for (var step = 1 << (int)Math.Floor(Math.Log2(_tree.Length)); step > 0; step >>= 1)
            {
                var next = index + step;
                if (next < _tree.Length && _tree[next] < k)
                {
                    index = next;
                    k -= _tree[next];
                }
            }
            return index + 1;
        }
    }

    /// <summary>
    /// Rebuild the index temperature day by day from the data that was available on that
    /// day: each indicator is scored from its own trailing 10-year window as of the latest
    /// observation on or before the date, the available weights are renormalised exactly as
    /// in <see cref="Evaluate"/>, and days whose available weight is below 40 are skipped.
    /// The last point equals the current temperature returned by <see cref="Evaluate"/>.
    /// </summary>
    private static List<DividendMetricPoint> BuildTemperatureHistory(
        List<DividendMetricPoint> peSeries,
        List<DividendMetricPoint> pbSeries,
        List<DividendMetricPoint> dySeries,
        List<DividendMetricPoint> spreadSeries,
        List<DividendMetricPoint> maSeries)
    {
        var dates = new SortedSet<DateTime>();
        AddDates(peSeries); AddDates(pbSeries); AddDates(dySeries);
        AddDates(spreadSeries); AddDates(maSeries);
        if (dates.Count == 0) return [];

        var peWindow = peSeries.Count > 0 ? new RollingWindowStats(peSeries) : null;
        var pbWindow = pbSeries.Count > 0 ? new RollingWindowStats(pbSeries) : null;
        var dyWindow = dySeries.Count > 0 ? new RollingWindowStats(dySeries) : null;
        var spreadWindow = spreadSeries.Count > 0 ? new RollingWindowStats(spreadSeries) : null;

        var history = new List<DividendMetricPoint>();
        var maIndex = 0;
        double? maValue = null;
        foreach (var date in dates)
        {
            while (maIndex < maSeries.Count && maSeries[maIndex].Date.Date <= date)
            {
                maValue = maSeries[maIndex].Value;
                maIndex++;
            }
            var pe = peWindow?.Advance(date) ?? WindowSnapshot.Empty;
            var pb = pbWindow?.Advance(date) ?? WindowSnapshot.Empty;
            var dy = dyWindow?.Advance(date) ?? WindowSnapshot.Empty;
            var spread = spreadWindow?.Advance(date) ?? WindowSnapshot.Empty;

            double weight = 0, weighted = 0;
            void Add(double w, double score)
            {
                weight += w;
                weighted += w * Math.Clamp(score, 0, 100);
            }
            if (pe.Percentile is not null) Add(WeightValuationPosition, pe.Percentile.Value);
            if (dy.Percentile is not null) Add(WeightDividendYield, 100 - dy.Percentile.Value);
            if (spread.Percentile is not null) Add(WeightSpread, 100 - spread.Percentile.Value);
            if (maValue is not null) Add(WeightMaDeviation, LinearScore(maValue.Value, MaScalePct));
            if (pe.Value is not null && pe.Median is > 0)
                Add(WeightPe, LinearScore((pe.Value.Value / pe.Median.Value - 1) * 100, PeScale * 100));
            if (pb.Percentile is not null) Add(WeightPb, pb.Percentile.Value);

            if (weight >= MinimumWeightForTemperature - 1e-9)
                history.Add(new DividendMetricPoint(date, Math.Clamp(weighted / weight, 0, 100)));
        }
        return history;

        void AddDates(List<DividendMetricPoint> series)
        {
            foreach (var point in series) dates.Add(point.Date.Date);
        }
    }

    /// <summary>
    /// Latest value plus its percentile / median over the trailing 10-year window
    /// (all available observations when history is shorter). Percentile needs at
    /// least two observations in the window.
    /// </summary>
    internal static DividendIndicatorStats ComputeStats(List<DividendMetricPoint> series, bool allowNegative)
    {
        if (series.Count == 0) return DividendIndicatorStats.Empty;
        var last = series[^1];
        var windowStart = last.Date.AddYears(-PercentileYears);
        var windowValues = new List<double>();
        DateTime? start = null;
        foreach (var p in series)
        {
            if (p.Date < windowStart) continue;
            start ??= p.Date;
            windowValues.Add(p.Value);
        }
        if (windowValues.Count == 0)
        {
            start = series[0].Date;
            foreach (var p in series) windowValues.Add(p.Value);
        }
        return new DividendIndicatorStats
        {
            Value = last.Value,
            Date = last.Date,
            Percentile = windowValues.Count >= 2 ? PercentileOf(windowValues, last.Value) : null,
            Median = Median(windowValues),
            WindowMin = windowValues.Count > 0 ? windowValues.Min() : null,
            WindowMax = windowValues.Count > 0 ? windowValues.Max() : null,
            SampleCount = windowValues.Count,
            StartDate = start ?? last.Date,
            Series = series,
        };
    }

    /// <summary>Find the latest yield on or before <paramref name="date"/> (series must be ascending).</summary>
    internal static (double? Yield, DateTime? Date) YieldAsOf(IReadOnlyList<GovernmentYieldPoint> ascending, DateTime date)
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

    internal static DateTime? MaxDate(params DateTime?[] dates)
    {
        DateTime? max = null;
        foreach (var d in dates)
            if (d is not null && (max is null || d.Value > max.Value)) max = d.Value;
        return max;
    }
}
