namespace BondWeather.Core.Models;

public enum BondGroup
{
    Rates,
    Credit,
    NegotiableCd,
    Other,
}

public enum PriceDirection
{
    Up,
    Down,
    Flat,
    NoQuote,
}

public enum WeatherKind
{
    Sunny,
    PartlyCloudy,
    Overcast,
    Rainy,
    Unknown,
}

public static class BondEnumExtensions
{
    public static string ToChinese(this BondGroup group) => group switch
    {
        BondGroup.Rates => "利率债",
        BondGroup.Credit => "信用债",
        BondGroup.NegotiableCd => "同业存单",
        _ => "其他",
    };

    public static string ToChinese(this WeatherKind weather) => weather switch
    {
        WeatherKind.Sunny => "晴",
        WeatherKind.PartlyCloudy => "多云",
        WeatherKind.Overcast => "阴",
        WeatherKind.Rainy => "雨",
        _ => "待更新",
    };

    public static string ToChinese(this PriceDirection direction) => direction switch
    {
        PriceDirection.Up => "涨",
        PriceDirection.Down => "跌",
        PriceDirection.Flat => "平",
        _ => "无昨收",
    };
}

/// <summary>One row of the live interbank feed after parsing, before metadata is attached.</summary>
public sealed record RawBondRecord(
    string DefinedCode,
    string BondCode,
    string Name,
    string TermText,
    double? RemainingYears,
    double? LatestYieldPct,
    double? YieldChangeBp,
    DateTime? TradeTime);

public sealed record RawMarketFeed(
    DateTime SourceTime,
    IReadOnlyList<RawBondRecord> Records,
    int RawRecordCount,
    int DuplicateCount);

public sealed record BondMetadata(
    string DefinedCode,
    string BondCode,
    string BondType,
    string Issuer,
    string Rating,
    double? CouponRate,
    string CouponFrequency);

/// <summary>A single bond in a market snapshot with its classification and model estimates.</summary>
public sealed class BondQuote
{
    public required string DefinedCode { get; init; }
    public required string BondCode { get; init; }
    public required string Name { get; init; }
    public string BondType { get; init; } = "";
    public string Issuer { get; init; } = "";
    public string Rating { get; init; } = "";
    public double? CouponRatePct { get; init; }
    public string CouponFrequency { get; init; } = "";
    public string TermText { get; init; } = "";
    public double RemainingYears { get; init; }
    public double? LatestYieldPct { get; init; }
    public double? YieldChangeBp { get; init; }
    public double ModifiedDuration { get; init; }
    public double Convexity { get; init; }
    /// <summary>Yield-driven price return in percent, excluding coupon accrual.</summary>
    public double? PriceReturnPct { get; init; }
    /// <summary>One-day coupon accrual estimate in percent.</summary>
    public double? CarryPct { get; init; }
    /// <summary>Price return plus estimated one-day carry, in percent.</summary>
    public double? TotalReturnPct { get; init; }
    /// <summary>Estimated daily "eggs"; one egg equals 0.01%.</summary>
    public double? Eggs { get; init; }
    public PriceDirection Direction { get; init; }
    public DateTime? TradeTime { get; init; }
    public BondGroup Group { get; init; } = BondGroup.Other;
    public string GroupName { get; init; } = "其他";
    public string RowKey { get; init; } = "";
    public string RowLabel { get; init; } = "其他";
    public string TermBucket { get; init; } = "";
    public bool IsClassified => Group != BondGroup.Other;
}

public sealed record MarketSnapshot(
    DateTime SourceTime,
    DateTime FetchedAt,
    IReadOnlyList<BondQuote> Bonds,
    int RawRecordCount,
    int DuplicateCount,
    bool IsFromCache = false,
    string? Notice = null)
{
    public int TotalUnique => Bonds.Count;
}

public sealed class Benchmarks
{
    public const string Composite = "new_composite";
    public const string Treasury = "treasury";
    public const string Credit = "credit";

    public static readonly IReadOnlyList<BenchmarkInfo> All =
    [
        new(Composite, "中债-新综合指数", "财富", "8a8b2ca0332abed20134ea76d8885831",
            "覆盖银行间与交易所的广谱债券组合，适合观察债市整体趋势。"),
        new(Treasury, "中债-国债总指数", "财富", "2c9081e50e8767dc010e879acb220021",
            "以国债为主要样本，更能反映无风险利率债的走势。"),
        new(Credit, "中债-信用债总指数", "财富", "8a8b2ca038d716f10138dadde8416adc",
            "覆盖信用类债券，可用于观察信用债市场的阶段表现。"),
    ];

    public static BenchmarkInfo Get(string id) =>
        All.FirstOrDefault(x => x.Id == id) ?? All[0];
}

public sealed record BenchmarkInfo(string Id, string Name, string Variant, string SourceId, string Description);
