namespace BondWeather.Core.Models;

/// <summary>One daily close of a gold series (international XAU or 沪金主连, date in Beijing calendar).</summary>
public sealed record GoldPricePoint(DateTime Date, double Close);

/// <summary>One minute point of a gold intraday session.</summary>
public sealed record GoldIntradayPoint(DateTime Time, double Price);

/// <summary>One observation of a gold valuation input (daily, weekly, monthly or quarterly; date = period date).</summary>
public sealed record GoldIndicatorPoint(DateTime Date, double Value);

/// <summary>
/// Raw inputs cached for the 黄金 page: international spot gold and 沪金主连
/// (intraday + daily, 新浪财经 with 东方财富 fallback), plus the valuation series behind
/// the three-layer model: US 10Y real yield (US Treasury), broad dollar index (Fed H.10),
/// WTI crude and COMEX copper (新浪财经), global central bank quarterly net buying (WGC),
/// geopolitical risk (GPR), US CPI (IMF), global gold mine average AISC (WGC / Metals Focus,
/// quarterly), gold ETF monthly net flow (GLD) and CFTC gold net long (Tradingster).
/// Ratios and derived series are built by the analytics layer.
/// </summary>
public sealed class GoldInputs
{
    public DateTime FetchedAt { get; set; }

    /// <summary>International spot gold XAU/USD daily closes.</summary>
    public List<GoldPricePoint> GoldDaily { get; set; } = [];
    public List<GoldIntradayPoint> Intraday { get; set; } = [];
    public double IntradayPreClose { get; set; }

    /// <summary>Shanghai gold main continuous (沪金主连, CNY/gram) daily closes.</summary>
    public List<GoldPricePoint> ShanghaiGoldDaily { get; set; } = [];
    public List<GoldIntradayPoint> ShanghaiIntraday { get; set; } = [];
    public double ShanghaiIntradayPreClose { get; set; }

    /// <summary>US 10Y Treasury real yield curve (daily, %).</summary>
    public List<GoldIndicatorPoint> RealYield { get; set; } = [];
    /// <summary>US Dollar Index DXY (daily).</summary>
    public List<GoldIndicatorPoint> DollarIndex { get; set; } = [];
    /// <summary>WTI crude futures (daily, USD/bbl).</summary>
    public List<GoldIndicatorPoint> WtiOil { get; set; } = [];
    /// <summary>COMEX copper futures (daily, USD/lb).</summary>
    public List<GoldIndicatorPoint> Copper { get; set; } = [];
    /// <summary>Global central bank net gold demand (quarterly, tonnes, World Gold Council).</summary>
    public List<GoldIndicatorPoint> CentralBankDemand { get; set; } = [];
    /// <summary>Caldara &amp; Iacoviello Geopolitical Risk Index (monthly).</summary>
    public List<GoldIndicatorPoint> GeopoliticalRisk { get; set; } = [];
    /// <summary>US CPI index (monthly, IMF IFS/CPI, 2010=100).</summary>
    public List<GoldIndicatorPoint> UsCpi { get; set; } = [];
    /// <summary>Global gold mine average all-in sustaining cost (quarterly, USD/oz, WGC / Metals Focus).</summary>
    public List<GoldIndicatorPoint> Aisc { get; set; } = [];
    /// <summary>SPDR Gold Shares (GLD) monthly net gold holdings change (tonnes).</summary>
    public List<GoldIndicatorPoint> EtfFlow { get; set; } = [];
    /// <summary>CFTC COMEX gold non-commercial net long (weekly, contracts).</summary>
    public List<GoldIndicatorPoint> CftcNetLong { get; set; } = [];

    public bool IsFromCache { get; set; }
}

public static class GoldIndicatorKeys
{
    public const string RealYield = "real_yield";
    public const string DollarIndex = "dollar_index";
    public const string GoldOilRatio = "gold_oil_ratio";
    public const string CentralBankBuying = "central_bank_buying";
    public const string GeopoliticalRisk = "geopolitical_risk";
    public const string GoldCopperRatio = "gold_copper_ratio";
    public const string RealGoldPrice = "real_gold_price";
    public const string GoldAiscRatio = "gold_aisc_ratio";
    public const string EtfFlow = "etf_flow";
    public const string CftcNetLong = "cftc_net_long";
    public const string TrendDeviation = "trend_deviation";
}
