namespace BondWeather.Core.Models;

public static class YieldCurveKeys
{
    public const string Treasury = "treasury";
    public const string Cdb = "cdb";
    public const string MtnAaa = "mtnaaa";
    public const string Ncd = "ncd";
}

public sealed record YieldCurvePoint(double Years, double ShiftBp);

/// <summary>A daily weather reading derived from the breadth of one official curve's tenors.</summary>
public sealed record CurveWeatherDay(
    DateTime Date,
    bool HasData,
    WeatherKind Weather,
    double? UpShare,
    int UpTenors,
    int DownTenors);

/// <summary>One trading day's 10-year China government bond yield (percent).</summary>
public sealed record GovernmentYieldPoint(DateTime Date, double YieldPct);

/// <summary>
/// Daily shifts of official ChinaBond yield curves, keyed by curve family.
/// Tenor is in years; the shift is current yield minus previous trading day's
/// yield in basis points (positive = yield up = price pressure).
/// </summary>
public sealed class YieldCurveShiftSet
{
    public DateTime AsOfDate { get; set; }
    public DateTime PreviousDate { get; set; }
    public Dictionary<string, List<YieldCurvePoint>> Curves { get; set; } = new();

    public double? ShiftAt(string curveKey, double years)
    {
        if (!Curves.TryGetValue(curveKey, out var points) || points.Count == 0) return null;
        var ordered = points.OrderBy(p => p.Years).ToList();
        if (years <= ordered[0].Years) return ordered[0].ShiftBp;
        if (years >= ordered[^1].Years) return ordered[^1].ShiftBp;
        for (var i = 1; i < ordered.Count; i++)
        {
            if (years > ordered[i].Years) continue;
            var a = ordered[i - 1];
            var b = ordered[i];
            var width = b.Years - a.Years;
            return width <= 1e-12 ? b.ShiftBp : a.ShiftBp + (b.ShiftBp - a.ShiftBp) * (years - a.Years) / width;
        }
        return ordered[^1].ShiftBp;
    }
}
