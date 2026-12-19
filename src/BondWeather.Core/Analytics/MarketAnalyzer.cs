using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

public static class MarketAnalyzer
{
    public static BondQuote CreateQuote(RawBondRecord raw, BondMetadata? metadata)
    {
        var cls = BondTaxonomy.Classify(raw, metadata);
        var direction = raw.LatestYieldPct is null
            ? PriceDirection.NoQuote
            : raw.YieldChangeBp switch
        {
            null => PriceDirection.NoQuote,
            < -1e-9 => PriceDirection.Up,
            > 1e-9 => PriceDirection.Down,
            _ => PriceDirection.Flat,
        };
        var duration = raw.LatestYieldPct is null
            ? 0
            : BondMath.ModifiedDuration(
                raw.RemainingYears ?? 0,
                raw.LatestYieldPct.Value,
                metadata?.CouponRate,
                metadata?.CouponFrequency);
        var convexity = raw.LatestYieldPct is null
            ? 0
            : BondMath.Convexity(
                raw.RemainingYears ?? 0,
                raw.LatestYieldPct.Value,
                metadata?.CouponRate,
                metadata?.CouponFrequency);
        double? priceReturn = direction == PriceDirection.NoQuote
            ? null
            : BondMath.PriceReturnPct(raw.YieldChangeBp, duration, convexity);
        double? carry = raw.LatestYieldPct is null ? null : BondMath.CarryPct(raw.LatestYieldPct.Value);
        double? totalReturn = priceReturn is null || carry is null ? null : priceReturn + carry;

        return new BondQuote
        {
            DefinedCode = raw.DefinedCode,
            BondCode = raw.BondCode,
            Name = raw.Name,
            BondType = metadata?.BondType ?? "",
            Issuer = metadata?.Issuer ?? "",
            Rating = metadata?.Rating ?? "",
            CouponRatePct = metadata?.CouponRate,
            CouponFrequency = metadata?.CouponFrequency ?? "",
            TermText = raw.TermText,
            RemainingYears = raw.RemainingYears ?? 0,
            LatestYieldPct = raw.LatestYieldPct,
            YieldChangeBp = raw.YieldChangeBp,
            ModifiedDuration = duration,
            Convexity = convexity,
            PriceReturnPct = priceReturn,
            CarryPct = carry,
            TotalReturnPct = totalReturn,
            Eggs = totalReturn is null ? null : BondMath.EggsFromReturnPct(totalReturn.Value),
            Direction = direction,
            TradeTime = raw.TradeTime,
            Group = cls.Group,
            GroupName = cls.Group.ToChinese(),
            RowKey = cls.RowKey,
            RowLabel = cls.RowLabel,
            TermBucket = cls.TermBucket,
        };
    }

    public static MarketAnalysis Analyze(MarketSnapshot snapshot, YieldCurveShiftSet? curveShifts = null)
    {
        var bonds = snapshot.Bonds;
        var rateBonds = bonds.Where(x => x.Group == BondGroup.Rates).ToList();
        var creditBonds = bonds.Where(x => x.Group == BondGroup.Credit).ToList();
        var cdBonds = bonds.Where(x => x.Group == BondGroup.NegotiableCd).ToList();

        var categories = new List<CategorySummary>
        {
            new(BondGroup.Rates, "利率债", "国债 · 政策性金融债 · 地方债", Stats(rateBonds)),
            new(BondGroup.Credit, "信用债", "中票 · 短融 · 银行金融债等", Stats(creditBonds)),
            new(BondGroup.NegotiableCd, "同业存单", "国有大行 · 股份行 · 城商行 · 农商行", Stats(cdBonds)),
        };

        var sections = new List<MatrixSection>
        {
            BuildSection(
                "rates", "利率债 · 期限矩阵", "发行人类型 × 剩余期限；颜色仅反映价格方向",
                BondGroup.Rates, BondTaxonomy.RateRows, BondTaxonomy.RateColumns, rateBonds),
            BuildSection(
                "credit", "信用债 · 品种矩阵", "品种 / 评级 × 剩余期限；未评级样本单独列示",
                BondGroup.Credit, BondTaxonomy.CreditRows, BondTaxonomy.CreditColumns, creditBonds),
            BuildSection(
                "cd", "同业存单 · 发行人矩阵", "发行人类型 × 剩余期限",
                BondGroup.NegotiableCd, BondTaxonomy.CdRows, BondTaxonomy.CdColumns, cdBonds),
        };

        var estimateGroups = new List<EstimateGroup>
        {
            EstimateGroupFor("rate_1_3", BondGroup.Rates, "利率债 · 短久期", "1–3年", "久期 0.9–2.8年",
                rateBonds.Where(x => x.RemainingYears >= 1 && x.RemainingYears < 3), curveShifts: curveShifts),
            EstimateGroupFor("rate_3_5", BondGroup.Rates, "利率债 · 中久期", "3–5年", "久期 2.6–4.7年",
                rateBonds.Where(x => x.RemainingYears >= 3 && x.RemainingYears < 5), curveShifts: curveShifts),
            EstimateGroupFor("rate_5_10", BondGroup.Rates, "利率债 · 中长久期", "5–10年/7–10年", "久期 4.0–8.2年",
                rateBonds.Where(x => x.RemainingYears >= 5 && x.RemainingYears < 10), curveShifts: curveShifts),
            EstimateGroupFor("rate_10p", BondGroup.Rates, "利率债 · 超长久期", "10年以上", "久期 7–26年",
                rateBonds.Where(x => x.RemainingYears >= 10), curveShifts: curveShifts),
            EstimateGroupFor("credit_short", BondGroup.Credit, "信用债 · 短债 / 中短债", "≤3年", "久期 0.5–2.8年",
                creditBonds.Where(x => x.RemainingYears <= 3), curveShifts: curveShifts),
            EstimateGroupFor("credit_long", BondGroup.Credit, "信用债 · 中长债", ">3年", "久期 2.7–9年",
                creditBonds.Where(x => x.RemainingYears > 3), curveShifts: curveShifts),
            EstimateGroupFor("cd_all", BondGroup.NegotiableCd, "同业存单", "≤1年为主", "久期 0.05–1年",
                cdBonds, curveShifts: curveShifts),
        };

        return new MarketAnalysis(
            snapshot.SourceTime,
            snapshot.FetchedAt,
            bonds.Count,
            bonds.Count(x => x.IsClassified),
            categories,
            sections,
            estimateGroups,
            bonds,
            snapshot.IsFromCache,
            snapshot.Notice);
    }

    public static MarketStats Stats(IEnumerable<BondQuote> quotes)
    {
        var items = quotes as IReadOnlyCollection<BondQuote> ?? quotes.ToList();
        var quoted = items.Where(x => x.Direction != PriceDirection.NoQuote).ToList();
        var up = quoted.Count(x => x.Direction == PriceDirection.Up);
        var down = quoted.Count(x => x.Direction == PriceDirection.Down);
        var flat = quoted.Count(x => x.Direction == PriceDirection.Flat);
        var valid = quoted.Count;
        var upShare = valid > 0 ? up / (double)valid : 0;
        var bp = quoted.Select(x => x.YieldChangeBp!.Value).OrderBy(x => x).ToArray();
        var returns = quoted.Select(x => x.PriceReturnPct!.Value).OrderBy(x => x).ToArray();
        var carry = quoted.Select(x => x.CarryPct!.Value).OrderBy(x => x).ToArray();
        var total = quoted.Select(x => x.TotalReturnPct!.Value).OrderBy(x => x).ToArray();
        var eggs = quoted.Select(x => x.Eggs!.Value).OrderBy(x => x).ToArray();

        return new MarketStats(
            items.Count,
            up,
            down,
            flat,
            items.Count - valid,
            upShare,
            WeatherFromShare(upShare, valid),
            Quantile(bp, 0.5),
            Quantile(returns, 0.5),
            Quantile(carry, 0.5),
            Quantile(total, 0.5),
            Quantile(eggs, 0.5),
            Quantile(eggs, 0.25),
            Quantile(eggs, 0.75),
            WilsonLower(up, valid),
            WilsonUpper(up, valid));
    }

    public static WeatherKind WeatherFromShare(double upShare, int validCount)
    {
        if (validCount <= 0) return WeatherKind.Unknown;
        return upShare switch
        {
            >= 0.80 => WeatherKind.Sunny,
            >= 0.50 => WeatherKind.PartlyCloudy,
            >= 0.30 => WeatherKind.Overcast,
            _ => WeatherKind.Rainy,
        };
    }

    private static MatrixSection BuildSection(
        string key,
        string title,
        string subtitle,
        BondGroup group,
        IReadOnlyList<RowDefinition> definitions,
        IReadOnlyList<string> columns,
        IReadOnlyList<BondQuote> source)
    {
        var rows = new List<MatrixRow>();
        foreach (var def in definitions)
        {
            var cells = new List<MatrixCell>();
            foreach (var column in columns)
            {
                var stats = Stats(source.Where(x => x.RowKey == def.Key && x.TermBucket == column));
                cells.Add(new MatrixCell(def.Key, def.Label, column, group, stats));
            }
            rows.Add(new MatrixRow(def.Key, def.Label, def.Hint, cells));
        }
        return new MatrixSection(key, title, subtitle, columns, rows);
    }

    private static EstimateGroup EstimateGroupFor(
        string key,
        BondGroup group,
        string title,
        string subtitle,
        string durationHint,
        IEnumerable<BondQuote> quotes,
        string? extraLabel = null,
        YieldCurveShiftSet? curveShifts = null)
    {
        var list = quotes as IReadOnlyList<BondQuote> ?? quotes.ToList();
        return new(key, group, title, subtitle, durationHint, Stats(list), extraLabel,
            FundReturnModel.Calculate(list, group, curveShifts));
    }

    /// <summary>Linear-interpolated quantile on an already sorted array.</summary>
    public static double? Quantile(IReadOnlyList<double> sorted, double q)
    {
        if (sorted.Count == 0) return null;
        if (sorted.Count == 1) return sorted[0];
        var position = (sorted.Count - 1) * Math.Clamp(q, 0, 1);
        var lo = (int)Math.Floor(position);
        var hi = (int)Math.Ceiling(position);
        if (lo == hi) return sorted[lo];
        return sorted[lo] + (sorted[hi] - sorted[lo]) * (position - lo);
    }

    private static double? WilsonLower(int up, int n) => Wilson(up, n, -1);
    private static double? WilsonUpper(int up, int n) => Wilson(up, n, 1);

    private static double? Wilson(int up, int n, int sign)
    {
        if (n <= 0) return null;
        const double z = 1.96;
        var p = up / (double)n;
        var denom = 1 + z * z / n;
        var centre = (p + z * z / (2 * n)) / denom;
        var margin = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / denom;
        return Math.Clamp(centre + sign * margin, 0, 1);
    }
}
