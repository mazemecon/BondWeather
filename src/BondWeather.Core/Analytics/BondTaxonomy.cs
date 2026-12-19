using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

public sealed record Classification(
    BondGroup Group,
    string RowKey,
    string RowLabel,
    string TermBucket);

public sealed record RowDefinition(string Key, string Label, string Hint);

/// <summary>
/// Stable, documented mapping from ChinaMoney bond type / issuer to the three
/// market buckets and to matrix rows. Every live bond receives a row; only bonds
/// that cannot be classified at all are left in "Other".
/// </summary>
public static class BondTaxonomy
{
    public static readonly string[] RateColumns = ["≤1年", "1–3年", "3–5年", "5–7年", "7–10年", ">10年"];
    public static readonly string[] CreditColumns = ["≤1年", "1–3年", "3–5年", "5–10年", ">10年"];
    public static readonly string[] CdColumns = ["≤1月", "1–3月", "3–6月", "6–9月", "9–12月"];

    public static readonly IReadOnlyList<RowDefinition> RateRows =
    [
        new("treasury", "国债", "财政部发行，含特别国债与附息国债"),
        new("cdb", "国开债", "国家开发银行发行"),
        new("exim", "进出口债", "中国进出口银行发行"),
        new("adb", "农发债", "中国农业发展银行发行"),
        new("local", "地方政府债", "地方政府发行"),
        new("agency", "政府支持债", "政府支持机构债，如铁道债"),
    ];

    public static readonly IReadOnlyList<RowDefinition> CreditRows =
    [
        new("mtn_aaa", "中票/企业债 AAA", "中期票据、企业债、绿色债务融资工具"),
        new("mtn_aa", "中票/企业债 AA+及以下", "非 AAA 的公开评级样本"),
        new("mtn_na", "中票/企业债 未评级", "数据源未提供有效债项评级"),
        new("cp_ppn", "短融/超短融/定向工具", "短期融资券、超短期融资券、PPN"),
        new("bank_bond", "银行金融债", "普通债、二级资本债、永续债、TLAC债"),
    ];

    public static readonly IReadOnlyList<RowDefinition> CdRows =
    [
        new("cd_big", "国有大行", "工商、农业、中国、建设、交通、邮储银行"),
        new("cd_joint", "股份制银行", "十二家全国性股份制商业银行"),
        new("cd_city", "城商行及其他", "城市商业银行、外资行及其他发行人"),
        new("cd_rural", "农商行", "农村商业银行、农村合作金融机构"),
    ];

    public static readonly IReadOnlyDictionary<BondGroup, IReadOnlyList<RowDefinition>> RowsByGroup =
        new Dictionary<BondGroup, IReadOnlyList<RowDefinition>>
        {
            [BondGroup.Rates] = RateRows,
            [BondGroup.Credit] = CreditRows,
            [BondGroup.NegotiableCd] = CdRows,
        };

    private static readonly string[] BigBanks =
        ["中国工商银行", "中国农业银行", "中国银行", "中国建设银行", "交通银行", "中国邮政储蓄银行"];

    private static readonly string[] JointStockBanks =
    [
        "招商银行", "兴业银行", "上海浦东发展银行", "浦发银行", "中信银行", "中国民生银行",
        "中国光大银行", "华夏银行", "平安银行", "广发银行", "浙商银行", "渤海银行", "恒丰银行",
    ];

    public static Classification Classify(RawBondRecord raw, BondMetadata? metadata)
    {
        var type = metadata?.BondType ?? "";
        var issuer = metadata?.Issuer ?? "";
        var rating = NormalizeRating(metadata?.Rating);

        if (type == "同业存单" || (type.Length == 0 && raw.Name.Contains("CD", StringComparison.OrdinalIgnoreCase)))
        {
            var row = ClassifyCdIssuer(issuer, raw.Name);
            return new(BondGroup.NegotiableCd, row.Key, row.Label, BucketCd(raw.RemainingYears));
        }

        if (type == "国债")
            return new(BondGroup.Rates, "treasury", "国债", BucketRate(raw.RemainingYears));
        if (type == "地方政府债")
            return new(BondGroup.Rates, "local", "地方政府债", BucketRate(raw.RemainingYears));
        if (type == "政府支持机构债券")
            return new(BondGroup.Rates, "agency", "政府支持债", BucketRate(raw.RemainingYears));
        if (type == "政策性金融债")
        {
            if (issuer.Contains("国家开发银行")) return new(BondGroup.Rates, "cdb", "国开债", BucketRate(raw.RemainingYears));
            if (issuer.Contains("进出口银行")) return new(BondGroup.Rates, "exim", "进出口债", BucketRate(raw.RemainingYears));
            if (issuer.Contains("农业发展银行")) return new(BondGroup.Rates, "adb", "农发债", BucketRate(raw.RemainingYears));
            return new(BondGroup.Rates, "rate_other", "其他利率债", BucketRate(raw.RemainingYears));
        }
        if (type == "外国主权政府人民币债券")
            return new(BondGroup.Rates, "rate_other", "其他利率债", BucketRate(raw.RemainingYears));

        if (type.Length == 0)
        {
            // Best-effort name fallback for a brand-new bond whose detail request failed.
            if (raw.Name.Contains("国债")) return new(BondGroup.Rates, "treasury", "国债", BucketRate(raw.RemainingYears));
            if (raw.Name.Contains("国开")) return new(BondGroup.Rates, "cdb", "国开债", BucketRate(raw.RemainingYears));
            if (raw.Name.Contains("进出口")) return new(BondGroup.Rates, "exim", "进出口债", BucketRate(raw.RemainingYears));
            if (raw.Name.Contains("农发")) return new(BondGroup.Rates, "adb", "农发债", BucketRate(raw.RemainingYears));
            if (raw.Name.Contains("存单")) return new(BondGroup.NegotiableCd, "cd_city", "城商行及其他", BucketCd(raw.RemainingYears));
            return new(BondGroup.Other, "", "待分类", "");
        }

        if (type is "中期票据" or "企业债" or "绿色债务融资工具")
        {
            if (rating == "AAA") return new(BondGroup.Credit, "mtn_aaa", "中票/企业债 AAA", BucketCredit(raw.RemainingYears));
            if (rating.Length > 0) return new(BondGroup.Credit, "mtn_aa", "中票/企业债 AA+及以下", BucketCredit(raw.RemainingYears));
            return new(BondGroup.Credit, "mtn_na", "中票/企业债 未评级", BucketCredit(raw.RemainingYears));
        }

        if (type is "短期融资券" or "超短期融资券" or "非公开定向债务融资工具" or "证券公司短期融资券")
            return new(BondGroup.Credit, "cp_ppn", "短融/超短融/定向工具", BucketCredit(raw.RemainingYears));

        if (type is "普通金融债" or "二级资本工具" or "无固定期限资本债券" or "TLAC非资本债券")
        {
            var isBank = issuer.Contains("银行") || issuer.Contains("信用社");
            return isBank
                ? new(BondGroup.Credit, "bank_bond", "银行金融债", BucketCredit(raw.RemainingYears))
                : new(BondGroup.Credit, "credit_other", "其他信用债", BucketCredit(raw.RemainingYears));
        }

        if (type is "资产支持票据" or "资产支持证券" or "保险公司资本补充债")
            return new(BondGroup.Credit, "credit_other", "其他信用债", BucketCredit(raw.RemainingYears));

        // Any future, unmapped credit instrument is still counted transparently.
        return new(BondGroup.Credit, "credit_other", "其他信用债", BucketCredit(raw.RemainingYears));
    }

    private static RowDefinition ClassifyCdIssuer(string issuer, string fallbackName)
    {
        if (BigBanks.Any(issuer.Contains)) return CdRows[0];
        if (JointStockBanks.Any(issuer.Contains)) return CdRows[1];
        if (issuer.Contains("农商") || issuer.Contains("农村商业") || issuer.Contains("农村合作")) return CdRows[3];
        if (issuer.Length > 0) return CdRows[2];

        if (BigBanks.Any(fallbackName.Contains)) return CdRows[0];
        if (JointStockBanks.Any(fallbackName.Contains)) return CdRows[1];
        return CdRows[2];
    }

    private static string NormalizeRating(string? rating)
    {
        var value = (rating ?? "").Trim().Replace("＋", "+").ToUpperInvariant();
        if (value is "" or "---" or "--" or "无" or "N/A") return "";
        var slash = value.IndexOf('/');
        if (slash >= 0) value = value[..slash].Trim();
        return value;
    }

    public static string BucketRate(double? years) => (years ?? 0) switch
    {
        <= 1 => RateColumns[0],
        <= 3 => RateColumns[1],
        <= 5 => RateColumns[2],
        <= 7 => RateColumns[3],
        <= 10 => RateColumns[4],
        _ => RateColumns[5],
    };

    public static string BucketCredit(double? years) => (years ?? 0) switch
    {
        <= 1 => CreditColumns[0],
        <= 3 => CreditColumns[1],
        <= 5 => CreditColumns[2],
        <= 10 => CreditColumns[3],
        _ => CreditColumns[4],
    };

    public static string BucketCd(double? years) => (years ?? 0) switch
    {
        <= 1 / 12.0 => CdColumns[0],
        <= 0.25 => CdColumns[1],
        <= 0.5 => CdColumns[2],
        <= 0.75 => CdColumns[3],
        _ => CdColumns[4],
    };

    public static IReadOnlyList<string> ColumnsFor(BondGroup group) => group switch
    {
        BondGroup.Rates => RateColumns,
        BondGroup.Credit => CreditColumns,
        BondGroup.NegotiableCd => CdColumns,
        _ => [],
    };
}
