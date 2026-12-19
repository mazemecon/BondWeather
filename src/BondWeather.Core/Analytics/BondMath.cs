namespace BondWeather.Core.Analytics;

/// <summary>
/// Duration and daily-return approximations used by the "egg" estimator.
/// The model is intentionally transparent: price move = -modified duration × yield change.
/// </summary>
public static class BondMath
{
    public static int ParseFrequency(string? text)
    {
        var value = (text ?? "").Trim();
        if (value.Length == 0) return 0;
        if (value.Contains("半年") || value.Contains("半年度")) return 2;
        if (value.Contains("季")) return 4;
        if (value.Contains("月")) return 12;
        if (value.Contains("到期") || value.Contains("零息") || value.Contains("贴现")) return 0;
        if (value.Contains("年") || value.Contains("其它") || value.Contains("其他")) return 1;
        return 0;
    }

    /// <summary>
    /// Approximate modified duration to maturity for a fixed-rate bond.
    /// For an unknown coupon we assume a par bond. Short instruments with no coupon
    /// (notably negotiation certificates of deposit) use the simple-discount formula.
    /// Early exercise / embedded options are not modelled.
    /// </summary>
    public static double ModifiedDuration(
        double remainingYears,
        double yieldPct,
        double? couponPct,
        string? couponFrequency)
    {
        if (remainingYears <= 0 || double.IsNaN(remainingYears)) return 0;
        var y = Math.Max(-0.05, yieldPct / 100.0);
        var m = ParseFrequency(couponFrequency);
        var hasCoupon = couponPct is > 0;
        var c = hasCoupon ? couponPct!.Value / 100.0 : y;

        if (remainingYears <= 0.12 || m == 0)
        {
            // Zero-coupon / money-market instruments: P = 100 / (1 + yT).
            var ky = Math.Max(0.0001, 1 + y * remainingYears);
            return Math.Clamp(remainingYears / ky, 0, remainingYears * 1.1);
        }

        if (!hasCoupon)
        {
            // Par bond: coupon equals yield, which is a useful duration proxy for
            // bonds without a reliable coupon field.
            m = remainingYears > 5 ? 2 : 1;
            c = y;
        }

        var periods = Math.Max(1, (int)Math.Round(remainingYears * m, MidpointRounding.AwayFromZero));
        var perYield = Math.Max(-0.04, y / m);
        var baseRate = 1 + perYield;
        if (baseRate <= 0.01) baseRate = 0.01;
        var coupon = c / m * 100.0;

        double price = 0, weighted = 0;
        for (var i = 1; i <= periods; i++)
        {
            var t = remainingYears - (periods - i) / (double)m;
            if (t <= 0) t = 1.0 / (m * 2.0);
            var cashFlow = coupon + (i == periods ? 100.0 : 0.0);
            var pv = cashFlow / Math.Pow(baseRate, t * m);
            price += pv;
            weighted += t * pv;
        }

        if (price <= 1e-9) return Math.Clamp(remainingYears, 0, 50);
        var macaulay = weighted / price;
        return Math.Clamp(macaulay / baseRate, 0, remainingYears * 1.2);
    }

    /// <summary>Annual convexity of the same cash-flow set used for modified duration.</summary>
    public static double Convexity(
        double remainingYears,
        double yieldPct,
        double? couponPct,
        string? couponFrequency)
    {
        if (remainingYears <= 0 || double.IsNaN(remainingYears)) return 0;
        var y = Math.Max(-0.05, yieldPct / 100.0);
        var m = ParseFrequency(couponFrequency);
        var hasCoupon = couponPct is > 0;
        var c = hasCoupon ? couponPct!.Value / 100.0 : y;

        if (remainingYears <= 0.12 || m == 0)
        {
            var ky = Math.Max(0.0001, 1 + y * remainingYears);
            return Math.Clamp(2 * remainingYears * remainingYears / (ky * ky), 0, remainingYears * remainingYears * 3);
        }
        if (!hasCoupon)
        {
            m = remainingYears > 5 ? 2 : 1;
            c = y;
        }

        var periods = Math.Max(1, (int)Math.Round(remainingYears * m, MidpointRounding.AwayFromZero));
        var perYield = Math.Max(-0.04, y / m);
        var baseRate = Math.Max(0.01, 1 + perYield);
        var coupon = c / m * 100.0;
        double price = 0, second = 0;
        for (var i = 1; i <= periods; i++)
        {
            var t = remainingYears - (periods - i) / (double)m;
            if (t <= 0) t = 1.0 / (m * 2.0);
            var cashFlow = coupon + (i == periods ? 100.0 : 0.0);
            var pv = cashFlow / Math.Pow(baseRate, t * m);
            price += pv;
            second += t * (t + 1.0 / m) * pv;
        }
        return price <= 1e-9 ? 0 : Math.Clamp(second / (price * baseRate * baseRate), 0, remainingYears * remainingYears * 3);
    }

    public static double? PriceReturnPct(double? yieldChangeBp, double modifiedDuration, double convexity = 0)
    {
        if (yieldChangeBp is null) return null;
        var dy = yieldChangeBp.Value / 10000.0;
        return (-modifiedDuration * dy + 0.5 * convexity * dy * dy) * 100.0;
    }

    /// <summary>One calendar day of coupon accrual, expressed in percent.</summary>
    public static double CarryPct(double yieldPct) => yieldPct / 365.0;

    public static double EggsFromReturnPct(double returnPct) => returnPct / 0.01;
}
