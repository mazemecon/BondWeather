using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

/// <summary>
/// Converts live interbank bond changes into a fund-level daily return range.
///
/// Fund daily total return ≈ daily coupon accrual − modified duration × Δyield
/// + convexity correction. Because an actual fund's duration, leverage and
/// holdings differ from any single bond, the endpoints span the group's 25th–75th
/// percentile modified durations multiplied by a typical 1.0–1.4x leverage band
/// (1.0–1.2x for negotiable certificates of deposit). This is deliberately a
/// model range, not a forecast of any specific fund's NAV.
/// </summary>
public static class FundReturnModel
{
    public static FundReturnRange? Calculate(
        IReadOnlyList<BondQuote> quotes,
        BondGroup group,
        YieldCurveShiftSet? curveShifts = null)
    {
        var valid = quotes
            .Where(q => q.YieldChangeBp is not null && q.LatestYieldPct is not null && q.ModifiedDuration > 0)
            .ToList();
        if (valid.Count == 0) return null;

        var bp = valid.Select(q => q.YieldChangeBp!.Value).OrderBy(x => x).ToArray();
        var durations = valid.Select(q => q.ModifiedDuration).OrderBy(x => x).ToArray();
        var convexities = valid.Select(q => Math.Max(0, q.Convexity)).OrderBy(x => x).ToArray();
        var carries = valid.Select(q => q.LatestYieldPct!.Value / 365.0).OrderBy(x => x).ToArray();

        // Prefer the official ChinaBond daily curve shift mapped to each bond's
        // remaining maturity, weighted by modified duration. The average of
        // bond-level quotation changes is noisy/stale (many bonds print 0bp), so
        // it is only a fallback while today's curve has not yet been published.
        var curveKey = group switch
        {
            BondGroup.Rates => YieldCurveKeys.Cdb,
            BondGroup.Credit => YieldCurveKeys.MtnAaa,
            BondGroup.NegotiableCd => YieldCurveKeys.Ncd,
            _ => null,
        };
        var benchmarkBp = 0.0;
        var benchmarkSource = "bond";
        if (curveShifts is not null && curveKey is not null)
        {
            var weighted = 0.0;
            var totalWeight = 0.0;
            var allMapped = true;
            foreach (var q in valid)
            {
                var shift = curveShifts.ShiftAt(curveKey, q.RemainingYears);
                if (shift is null) { allMapped = false; break; }
                weighted += shift.Value * q.ModifiedDuration;
                totalWeight += q.ModifiedDuration;
            }
            if (allMapped && totalWeight > 0)
            {
                benchmarkBp = weighted / totalWeight;
                benchmarkSource = "curve";
            }
        }
        if (benchmarkSource == "bond")
        {
            // Fallback: equal-weight fund proxy. A 10% trimmed mean keeps the
            // aggregate direction while preventing a few extreme/erroneous bond
            // prints from dominating the portfolio-level estimate.
            benchmarkBp = TrimmedMean(bp, 0.10);
        }
        var medianDuration = Math.Max(0.01, Quantile(durations, 0.5));
        var dLow = Quantile(durations, 0.25);
        var dHigh = Quantile(durations, 0.75);
        if (valid.Count < 4 || dHigh - dLow < 0.05)
        {
            dLow = medianDuration * 0.85;
            dHigh = medianDuration * 1.15;
        }
        dLow = Math.Max(0.01, dLow);
        dHigh = Math.Max(dLow, dHigh);
        var maxLeverage = group == BondGroup.NegotiableCd ? 1.20 : 1.40;
        var effectiveLow = dLow;
        var effectiveHigh = Math.Max(effectiveLow, dHigh * maxLeverage);

        var carry = Quantile(carries, 0.5);
        var carryLow = Quantile(carries, 0.25);
        var carryHigh = Quantile(carries, 0.75);
        var convexity = Math.Max(0, Quantile(convexities, 0.5));
        // Use the robust equal-weight benchmark move (as in the fund-level
        // formula), then span the group's duration distribution and the
        // leverage band to reflect differences between actual funds.
        var dy = benchmarkBp / 10000.0;

        // Convexity scales with the square of the effective yield move: a levered
        // exposure E sees approximately E / medianDuration times the base yield move.
        double PriceReturnPct(double exposure, double dy)
        {
            var effectiveDy = dy * exposure / medianDuration;
            return (-exposure * dy + 0.5 * convexity * effectiveDy * effectiveDy) * 100.0;
        }

        var prices = new[]
        {
            PriceReturnPct(effectiveLow, dy),
            PriceReturnPct(effectiveHigh, dy),
        };
        var lowReturn = carryLow + prices.Min();
        var highReturn = carryHigh + prices.Max();
        var lowEggs = RoundEggs(lowReturn);
        var highEggs = RoundEggs(highReturn);
        if (lowEggs > highEggs) (lowEggs, highEggs) = (highEggs, lowEggs);
        if (lowEggs == highEggs)
        {
            // Even a flat benchmark print has fund-level rounding/timing/fee
            // uncertainty; keep at least a ±1 egg model band instead of
            // presenting a single exact point.
            lowEggs -= 1;
            highEggs += 1;
            lowReturn -= 0.01;
            highReturn += 0.01;
        }

        return new FundReturnRange(
            benchmarkBp,
            carry,
            lowReturn,
            highReturn,
            (lowReturn + highReturn) / 2.0,
            lowEggs,
            highEggs,
            (lowEggs + highEggs) / 2.0,
            dLow,
            dHigh,
            effectiveHigh,
            medianDuration,
            convexity,
            maxLeverage,
            valid.Count,
            benchmarkSource);
    }

    /// <summary>One egg = 0.01%, so eggs = percent return × 100; round half away from zero.</summary>
    public static int RoundEggs(double returnPct) =>
        (int)Math.Round(returnPct * 100.0, MidpointRounding.AwayFromZero);

    private static double TrimmedMean(IReadOnlyList<double> sorted, double fraction)
    {
        if (sorted.Count == 0) return 0;
        var cut = fraction > 0 && sorted.Count >= 10 ? (int)Math.Floor(sorted.Count * fraction) : 0;
        cut = Math.Min(cut, (sorted.Count - 1) / 2);
        var sum = 0.0;
        var count = 0;
        for (var i = cut; i < sorted.Count - cut; i++)
        {
            sum += sorted[i];
            count++;
        }
        return count == 0 ? 0 : sum / count;
    }

    private static double Quantile(IReadOnlyList<double> sorted, double q) =>
        MarketAnalyzer.Quantile(sorted, q) ?? 0;
}
