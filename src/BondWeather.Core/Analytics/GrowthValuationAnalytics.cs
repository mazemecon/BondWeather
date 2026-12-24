using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

/// <summary>
/// Valuation and temperature maths for the 成长 page (v1.28.0 dedicated growth model).
/// Every indicator is mapped to a 0-100 "heat" score (higher = more expensive / hotter);
/// the index temperature is the base-weight average of the available indicators
/// (weights renormalised), and the composite 成长温度计 averages the index temperatures
/// weighted by how much indicator weight each index has data for.
///
/// Indicators and direction (base weights sum to 100):
///   历史点位 15%    index close level (10-year percentile)           heat = percentile
///   成长比值 15%    中证红利 000922 close / index close (percentile)  heat = 100 - percentile
///   PB 10%          price-to-book (10-year percentile)                heat = percentile
///   PE 10%          price-to-earnings TTM (10-year percentile)        heat = percentile
///   PS 10%          price-to-sales TTM (10-year percentile)           heat = percentile
///   ROE 10%         quarterly ROE (10-year percentile)                heat = 100 - percentile
///   ERP 10%         1/PE - 10Y government yield (percentile)          heat = 100 - percentile
///   PEG 10%         PE / net-profit YoY growth (percentile)           heat = percentile
///   股息率 5%       dividend yield (10-year percentile)               heat = 100 - percentile
///   自由现金流 5%   cash-flow yield proxy 100 / P/CF (percentile)      heat = 100 - percentile
///
/// Missing indicators (e.g. ROE / PEG for 恒生互联网, whose financial-indicator file is
/// not published) are dropped and the remaining weights renormalised. An index needs
/// indicators worth at least 40 weight points to receive a temperature.
/// </summary>
public static class GrowthValuationAnalytics
{
    public const string ZoneUnavailable = DividendValuationAnalytics.ZoneUnavailable;
    public const string ZoneUnavailableLabel = DividendValuationAnalytics.ZoneUnavailableLabel;

    // ---- Base weights (sum = 100; order follows the user-specified model) ----
    public const double WeightHistoricalLevel = 15;
    public const double WeightGrowthRatio = 15;
    public const double WeightPb = 10;
    public const double WeightPe = 10;
    public const double WeightPs = 10;
    public const double WeightRoe = 10;
    public const double WeightErp = 10;
    public const double WeightPeg = 10;
    public const double WeightDividendYield = 5;
    public const double WeightFcf = 5;

    public const int PercentileYears = DividendValuationAnalytics.PercentileYears;
    public const double MinimumWeightForTemperature = DividendValuationAnalytics.MinimumWeightForTemperature;

    /// <summary>
    /// Indicator keys / names / base weights, ordered by descending weight so the card
    /// grid and thermometer components read from the heaviest weight (ties keep the
    /// model order: 历史点位 before 成长比值; PB, PE, PS, ROE, ERP, PEG; 股息率 before 自由现金流).
    /// </summary>
    public static readonly IReadOnlyList<(string Key, string Name, double Weight)> ComponentCatalog =
    [
        ("historical_level", "历史点位", WeightHistoricalLevel),
        ("growth_ratio", "成长比值", WeightGrowthRatio),
        ("pb", "PB", WeightPb),
        ("pe", "PE", WeightPe),
        ("ps", "PS", WeightPs),
        ("roe", "ROE", WeightRoe),
        ("erp", "股权风险溢价", WeightErp),
        ("peg", "PEG", WeightPeg),
        ("dividend_yield", "股息率", WeightDividendYield),
        ("fcf", "自由现金流", WeightFcf),
    ];

    /// <summary>
    /// Build the derived metrics and temperature of one growth index.
    /// <paramref name="dividendBenchmark"/> supplies 中证红利 (000922) daily closes for
    /// the 成长比值 indicator; when absent, that indicator is treated as missing.
    /// </summary>
    public static DividendValuationMetrics Evaluate(
        DividendIndexInfo info,
        DividendValuationRaw? raw,
        IReadOnlyList<DividendIndexPoint> prices,
        IReadOnlyList<GovernmentYieldPoint> yields,
        IReadOnlyList<DividendIndexPoint>? dividendBenchmark = null)
    {
        // ---- Daily valuation series: PE / PB / PS / dividend yield / P/CF ----
        var peSeries = DividendValuationAnalytics.NormalizeSeries(raw?.PeSeries, allowNegative: false);
        var pbSeries = DividendValuationAnalytics.NormalizeSeries(raw?.PbSeries, allowNegative: false);
        var psSeries = DividendValuationAnalytics.NormalizeSeries(raw?.PsSeries, allowNegative: false);
        var dySeries = DividendValuationAnalytics.NormalizeSeries(raw?.DividendYieldSeries, allowNegative: false);
        var cfSeries = DividendValuationAnalytics.NormalizeSeries(raw?.CashFlowSeries, allowNegative: false);

        var pe = ComputeStats(peSeries, allowNegative: false);
        var pb = ComputeStats(pbSeries, allowNegative: false);
        var ps = ComputeStats(psSeries, allowNegative: false);
        var dy = ComputeStats(dySeries, allowNegative: false);

        // Cash-flow yield proxy for free cash flow: 100 / price-to-cash-flow TTM (%).
        var fcfSeries = cfSeries.Select(p => new DividendMetricPoint(p.Date, 100.0 / p.Value)).ToList();
        var fcf = ComputeStats(fcfSeries, allowNegative: false);

        // ---- Equity risk premium: earnings yield (100 / PE) minus the 10-year yield ----
        var yieldSeries = (yields ?? [])
            .Where(x => x.YieldPct > 0 && !double.IsNaN(x.YieldPct) && !double.IsInfinity(x.YieldPct))
            .OrderBy(x => x.Date)
            .ToList();
        double? tenYearYield = null;
        DateTime? tenYearDate = null;
        var erpSeries = new List<DividendMetricPoint>();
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
                if (runningYield is not null)
                    erpSeries.Add(new DividendMetricPoint(point.Date, 100.0 / point.Value - runningYield.Value));
            }
            var lastPe = peSeries[^1];
            var (latestYield, latestYieldDate) = DividendValuationAnalytics.YieldAsOf(yieldSeries, lastPe.Date);
            tenYearYield = latestYield;
            tenYearDate = latestYieldDate;
        }
        var erp = erpSeries.Count > 0
            ? ComputeStats(erpSeries, allowNegative: true)
            : DividendIndicatorStats.Empty;

        // ---- Quarterly ROE and net-profit YoY growth (report-period points) ----
        var roeSeries = DividendValuationAnalytics.NormalizeSeries(raw?.RoeSeries, allowNegative: true);
        var growthSeries = DividendValuationAnalytics.NormalizeSeries(raw?.NetProfitGrowthSeries, allowNegative: true);
        var roe = ComputeStats(roeSeries, allowNegative: true);

        // PEG = PE(TTM) / latest positive net-profit YoY growth (%), aligned point in time.
        var pegSeries = BuildPegSeries(peSeries, growthSeries);
        var peg = ComputeStats(pegSeries, allowNegative: false);

        // ---- Index level (历史点位) and 成长比值 (中证红利 / index) ----
        var normalizedPrices = DividendAnalytics.Normalize(prices ?? []);
        var priceSeries = normalizedPrices
            .Select(p => new DividendMetricPoint(p.Date.Date, p.Close))
            .ToList();
        var historicalLevel = ComputeStats(priceSeries, allowNegative: false);
        var ratioSeries = BuildRatioSeries(normalizedPrices, dividendBenchmark);
        var growthRatio = ComputeStats(ratioSeries, allowNegative: false);

        var priceDate = normalizedPrices.Count > 0 ? normalizedPrices[^1].Date.Date : (DateTime?)null;

        // Latest observation across every indicator series.
        var valuationDate = DividendValuationAnalytics.MaxDate(
            pe.Date, pb.Date, ps.Date, dy.Date, fcf.Date, erp.Date,
            roe.Date, peg.Date, historicalLevel.Date, growthRatio.Date, raw?.ValuationDate);

        // Daily history of the index temperature, rebuilt from the data available on each day.
        var temperatureHistory = BuildTemperatureHistory(
            peSeries, pbSeries, psSeries, dySeries, fcfSeries, erpSeries,
            roeSeries, pegSeries, priceSeries, ratioSeries);

        // ---- Temperature ----
        var candidates = new List<(string Key, string Name, double Weight, double? Raw, double? Score)>
        {
            ("historical_level", "历史点位", WeightHistoricalLevel, historicalLevel.Value, historicalLevel.Percentile),
            ("growth_ratio", "成长比值", WeightGrowthRatio, growthRatio.Value, Invert(growthRatio.Percentile)),
            ("pb", "PB", WeightPb, pb.Value, pb.Percentile),
            ("pe", "PE", WeightPe, pe.Value, pe.Percentile),
            ("ps", "PS", WeightPs, ps.Value, ps.Percentile),
            ("roe", "ROE", WeightRoe, roe.Value, Invert(roe.Percentile)),
            ("erp", "股权风险溢价", WeightErp, erp.Value, Invert(erp.Percentile)),
            ("peg", "PEG", WeightPeg, peg.Value, peg.Percentile),
            ("dividend_yield", "股息率", WeightDividendYield, dy.Value, Invert(dy.Percentile)),
            ("fcf", "自由现金流", WeightFcf, fcf.Value, Invert(fcf.Percentile)),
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
            PsStats = ps,
            RoeStats = roe,
            ErpStats = erp,
            FcfStats = fcf,
            HistoricalLevelStats = historicalLevel,
            GrowthRatioStats = growthRatio,
            PegStats = peg,
            PriceSampleDays = normalizedPrices.Count,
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

    /// <summary>Daily history of the composite 成长温度计 (same chaining rule as 红利).</summary>
    public static List<DividendMetricPoint> BuildCompositeHistory(IReadOnlyList<DividendValuationMetrics> metrics) =>
        DividendValuationAnalytics.BuildCompositeHistory(metrics);

    public static string ZoneKeyFor(double? temperature) => DividendValuationAnalytics.ZoneKeyFor(temperature);

    public static string ZoneLabelFor(string zoneKey) => DividendValuationAnalytics.ZoneLabelFor(zoneKey);

    public static string WindowLabel(DateTime? start, DateTime? end) =>
        DividendValuationAnalytics.WindowLabel(start, end);

    private static DividendIndicatorStats ComputeStats(List<DividendMetricPoint> series, bool allowNegative) =>
        DividendValuationAnalytics.ComputeStats(series, allowNegative);

    private static double? Invert(double? percentile) => percentile is null ? null : 100 - percentile.Value;

    /// <summary>
    /// PEG series: for every daily PE observation use the latest published net-profit
    /// YoY growth on or before that date; only positive growth yields a PEG value.
    /// </summary>
    private static List<DividendMetricPoint> BuildPegSeries(
        List<DividendMetricPoint> peSeries,
        List<DividendMetricPoint> growthSeries)
    {
        if (peSeries.Count == 0 || growthSeries.Count == 0) return [];
        var byDate = new Dictionary<DateTime, double>();
        var gi = 0;
        double? growth = null;
        foreach (var pePoint in peSeries)
        {
            while (gi < growthSeries.Count && growthSeries[gi].Date.Date <= pePoint.Date.Date)
            {
                growth = growthSeries[gi].Value;
                gi++;
            }
            if (growth is > 0 && pePoint.Value > 0)
                byDate[pePoint.Date.Date] = pePoint.Value / growth.Value;
        }
        return byDate.OrderBy(x => x.Key).Select(x => new DividendMetricPoint(x.Key, x.Value)).ToList();
    }

    /// <summary>
    /// 成长比值 series: 中证红利 (000922) close divided by the growth index close, paired
    /// on each growth-index trading day with the benchmark's latest close on or before it.
    /// </summary>
    private static List<DividendMetricPoint> BuildRatioSeries(
        IReadOnlyList<DividendIndexPoint> prices,
        IReadOnlyList<DividendIndexPoint>? benchmark)
    {
        if (prices.Count == 0 || benchmark is null || benchmark.Count == 0) return [];
        var bench = benchmark
            .Where(p => p.Close > 0 && !double.IsNaN(p.Close) && !double.IsInfinity(p.Close))
            .GroupBy(p => p.Date.Date)
            .Select(g => new DividendIndexPoint(g.Key, g.Last().Close))
            .OrderBy(p => p.Date)
            .ToList();
        if (bench.Count == 0) return [];

        var byDate = new Dictionary<DateTime, double>();
        var bi = 0;
        double? benchClose = null;
        foreach (var price in prices)
        {
            while (bi < bench.Count && bench[bi].Date.Date <= price.Date.Date)
            {
                benchClose = bench[bi].Close;
                bi++;
            }
            if (benchClose is > 0 && price.Close > 0)
                byDate[price.Date.Date] = benchClose.Value / price.Close;
        }
        return byDate.OrderBy(x => x.Key).Select(x => new DividendMetricPoint(x.Key, x.Value)).ToList();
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
        List<DividendMetricPoint> psSeries,
        List<DividendMetricPoint> dySeries,
        List<DividendMetricPoint> fcfSeries,
        List<DividendMetricPoint> erpSeries,
        List<DividendMetricPoint> roeSeries,
        List<DividendMetricPoint> pegSeries,
        List<DividendMetricPoint> priceSeries,
        List<DividendMetricPoint> ratioSeries)
    {
        var dates = new SortedSet<DateTime>();
        AddDates(peSeries); AddDates(pbSeries); AddDates(psSeries); AddDates(dySeries);
        AddDates(fcfSeries); AddDates(erpSeries); AddDates(roeSeries); AddDates(pegSeries);
        AddDates(priceSeries); AddDates(ratioSeries);
        if (dates.Count == 0) return [];

        var peWindow = peSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(peSeries) : null;
        var pbWindow = pbSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(pbSeries) : null;
        var psWindow = psSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(psSeries) : null;
        var dyWindow = dySeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(dySeries) : null;
        var fcfWindow = fcfSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(fcfSeries) : null;
        var erpWindow = erpSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(erpSeries) : null;
        var roeWindow = roeSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(roeSeries) : null;
        var pegWindow = pegSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(pegSeries) : null;
        var priceWindow = priceSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(priceSeries) : null;
        var ratioWindow = ratioSeries.Count > 0 ? new DividendValuationAnalytics.RollingWindowStats(ratioSeries) : null;

        var history = new List<DividendMetricPoint>();
        foreach (var date in dates)
        {
            var pe = peWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var pb = pbWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var ps = psWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var dy = dyWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var fcf = fcfWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var erp = erpWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var roe = roeWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var peg = pegWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var price = priceWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;
            var ratio = ratioWindow?.Advance(date) ?? DividendValuationAnalytics.WindowSnapshot.Empty;

            double weight = 0, weighted = 0;
            void Add(double w, double score)
            {
                weight += w;
                weighted += w * Math.Clamp(score, 0, 100);
            }
            if (price.Percentile is not null) Add(WeightHistoricalLevel, price.Percentile.Value);
            if (ratio.Percentile is not null) Add(WeightGrowthRatio, 100 - ratio.Percentile.Value);
            if (pb.Percentile is not null) Add(WeightPb, pb.Percentile.Value);
            if (pe.Percentile is not null) Add(WeightPe, pe.Percentile.Value);
            if (ps.Percentile is not null) Add(WeightPs, ps.Percentile.Value);
            if (roe.Percentile is not null) Add(WeightRoe, 100 - roe.Percentile.Value);
            if (erp.Percentile is not null) Add(WeightErp, 100 - erp.Percentile.Value);
            if (peg.Percentile is not null) Add(WeightPeg, peg.Percentile.Value);
            if (dy.Percentile is not null) Add(WeightDividendYield, 100 - dy.Percentile.Value);
            if (fcf.Percentile is not null) Add(WeightFcf, 100 - fcf.Percentile.Value);

            if (weight >= MinimumWeightForTemperature - 1e-9)
                history.Add(new DividendMetricPoint(date, Math.Clamp(weighted / weight, 0, 100)));
        }
        return history;

        void AddDates(List<DividendMetricPoint> series)
        {
            foreach (var point in series) dates.Add(point.Date.Date);
        }
    }
}
