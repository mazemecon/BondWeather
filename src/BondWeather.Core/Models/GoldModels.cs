namespace BondWeather.Core.Models;

/// <summary>One daily close of a gold / macro series (date in Beijing calendar).</summary>
public sealed record GoldPricePoint(DateTime Date, double Close);

/// <summary>One minute point of the gold intraday session.</summary>
public sealed record GoldIntradayPoint(DateTime Time, double Price);

/// <summary>One observation of a gold valuation input (daily or monthly, date = first day).</summary>
public sealed record GoldIndicatorPoint(DateTime Date, double Value);

/// <summary>
/// Raw inputs cached for the 黄金 page: spot gold (intraday + daily) and the six
/// valuation series (US 10Y TIPS real yield, dollar index, WTI, COMEX copper,
/// PBoC gold reserves, US EPU). Ratios are derived by the analytics layer.
/// </summary>
public sealed class GoldInputs
{
    public DateTime FetchedAt { get; set; }
    public List<GoldPricePoint> GoldDaily { get; set; } = [];
    public List<GoldIntradayPoint> Intraday { get; set; } = [];
    public double IntradayPreClose { get; set; }
    public List<GoldIndicatorPoint> RealYield { get; set; } = [];
    public List<GoldIndicatorPoint> DollarIndex { get; set; } = [];
    public List<GoldIndicatorPoint> WtiOil { get; set; } = [];
    public List<GoldIndicatorPoint> Copper { get; set; } = [];
    /// <summary>China official gold reserves, 万盎司 (monthly levels).</summary>
    public List<GoldIndicatorPoint> GoldReserves { get; set; } = [];
    /// <summary>US News-Based Economic Policy Uncertainty Index (monthly).</summary>
    public List<GoldIndicatorPoint> UsEpu { get; set; } = [];
    public bool IsFromCache { get; set; }
}

public static class GoldIndicatorKeys
{
    public const string RealYield = "real_yield";
    public const string DollarIndex = "dollar_index";
    public const string GoldOilRatio = "gold_oil_ratio";
    public const string GoldCopperRatio = "gold_copper_ratio";
    public const string CentralBankBuying = "central_bank_buying";
    public const string UsEpu = "us_epu";
}
