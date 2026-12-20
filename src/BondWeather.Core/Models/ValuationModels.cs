namespace BondWeather.Core.Models;

/// <summary>One trading day's yield (percent) read from a ChinaBond curve/tenor history table.</summary>
public sealed record CurveYieldPoint(DateTime Date, double YieldPct);

/// <summary>One trading day's CSI 300 close and published price-to-earnings ratio.</summary>
public sealed record EquityValuationPoint(DateTime Date, double Close, double? Pe);

/// <summary>Raw inputs cached for the valuation page.</summary>
public sealed class ValuationInputs
{
    public DateTime FetchedAt { get; set; }
    public List<CurveYieldPoint> Treasury1Y { get; set; } = [];
    public List<CurveYieldPoint> Treasury5Y { get; set; } = [];
    public List<CurveYieldPoint> Treasury10Y { get; set; } = [];
    public List<CurveYieldPoint> AaaMtn5Y { get; set; } = [];
    public List<EquityValuationPoint> Csi300 { get; set; } = [];
    public bool IsFromCache { get; set; }
}

/// <summary>Bond-market temperature bucket: hotter means richer / more expensive.</summary>
public enum ValuationZone
{
    Frozen,
    Cool,
    Neutral,
    Warm,
    Overheated,
}

/// <summary>Relative attractiveness bucket from the equity-bond spread percentile.</summary>
public enum EquityBondZone
{
    EquityAttractive,
    EquityLean,
    Balanced,
    BondLean,
    BondAttractive,
}

/// <summary>One trading day's bond-market temperature reading (0-100).</summary>
public sealed record ThermometerHistoryPoint(DateTime Date, double Score);

public static class ValuationKeys
{
    public const string YieldLevel = "yield_level";
    public const string TermSpread = "term_spread";
    public const string CreditSpread = "credit_spread";
    public const string EquityBondRatio = "equity_bond_ratio";
    public const string Spread = "spread";
}
