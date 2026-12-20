using System.Text.Json;
using BondWeather.Core;
using BondWeather.Core.Analytics;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.Core.Tests;

public class BondMathTests
{
    [Fact]
    public void Par_bond_modified_duration_matches_closed_form()
    {
        // 5-year annual par bond at 2%: Macaulay = (1+y)/y * (1-(1+y)^-n); Mod = Mac/(1+y).
        var d = BondMath.ModifiedDuration(5, 2.0, 2.0, "年");
        Assert.InRange(d, 4.70, 4.72);
    }

    [Fact]
    public void Zero_coupon_short_bill_uses_simple_discount_duration()
    {
        var d = BondMath.ModifiedDuration(1.0, 2.0, null, "到期");
        Assert.Equal(1.0 / 1.02, d, 6);
    }

    [Fact]
    public void Unknown_coupon_uses_par_bond_proxy_and_long_duration_is_larger()
    {
        var d5 = BondMath.ModifiedDuration(5, 2.0, null, "");
        var d30 = BondMath.ModifiedDuration(30, 2.0, null, "");
        Assert.InRange(d5, 4.5, 5.0);
        Assert.InRange(d30, 18, 30);
    }

    [Fact]
    public void Price_return_is_opposite_to_yield_change()
    {
        var price = BondMath.PriceReturnPct(-5.0, 4.0);
        Assert.Equal(0.20, price!.Value, 6);
        Assert.Equal(-0.20, BondMath.PriceReturnPct(5.0, 4.0)!.Value, 6);
        Assert.Null(BondMath.PriceReturnPct(null, 4.0));
    }

    [Fact]
    public void Daily_carry_and_eggs_follow_the_documented_definition()
    {
        Assert.Equal(2.0 / 365.0, BondMath.CarryPct(2.0), 8);
        Assert.Equal(1.5, BondMath.EggsFromReturnPct(0.015), 8);
    }

    [Fact]
    public void Convexity_adds_a_small_positive_second_order_term()
    {
        var convexity = BondMath.Convexity(5, 2.0, 2.0, "年");
        Assert.True(convexity > 0);
        Assert.True(BondMath.PriceReturnPct(5.0, 4.0, convexity) >
                    BondMath.PriceReturnPct(5.0, 4.0, 0));
        Assert.Equal(2 * 1.0 * 1.0 / (1.02 * 1.02), BondMath.Convexity(1.0, 2.0, null, "到期"), 6);
    }
}

public class ChinaMoneyParserTests
{
    private const string Feed = """
        {
          "head": {"tstext": "2026-12-18 16:10:59"},
          "records": [
            {"code":"a","bondcode":"2600004","abdAssetEncdShrtDesc":"26超长特别国债04","bp":"2.25","bpNum":-2.25,"dmiLatestContraRate":"1.9490","termToMaturity":"29.52Y","showDate":"2026-12-18 16:10:58"},
            {"code":"b","bondcode":"260410","abdAssetEncdShrtDesc":"26农发10","bp":"0.00","bpNum":1,"dmiLatestContraRate":"1.6425","termToMaturity":"9.55Y","showDate":"2026-12-18 16:10:56"},
            {"code":"c","bondcode":"2600002","abdAssetEncdShrtDesc":"26超长特别国债02","bp":"0.46","bpNum":-0.46,"dmiLatestContraRate":"1.9590","termToMaturity":"29.35Y","showDate":"2026-12-18 16:10:55"},
            {"code":"d","bondcode":"232680059","abdAssetEncdShrtDesc":"26工行二级资本债08A(BC)","bp":"0.44","bpNum":0.44,"dmiLatestContraRate":"1.8197","termToMaturity":"4.96Y+5Y","showDate":"2026-12-18 16:10:58"},
            {"code":"e","bondcode":"102480502","abdAssetEncdShrtDesc":"24天地源MTN001","bp":"---","bpNum":null,"dmiLatestContraRate":"3.9468","termToMaturity":"51D","showDate":"2026-12-18 16:10:58"},
            {"code":"f","bondcode":"999999","abdAssetEncdShrtDesc":"暂无收益率样本","bp":"---","bpNum":null,"dmiLatestContraRate":"---","termToMaturity":"1Y","showDate":"2026-12-18 15:00:00"},
            {"code":"a","bondcode":"2600004","abdAssetEncdShrtDesc":"26超长特别国债04","bp":"2.25","bpNum":-2.25,"dmiLatestContraRate":"1.9490","termToMaturity":"29.52Y","showDate":"2026-12-18 16:10:58"},
            {"code":"old","bondcode":"old","abdAssetEncdShrtDesc":"上一交易日旧券","bp":"1.0","bpNum":1,"dmiLatestContraRate":"2.0","termToMaturity":"1Y","showDate":"2026-12-17 16:10:58"}
          ]
        }
        """;

    [Fact]
    public void Parser_deduplicates_filters_stale_dates_and_reads_signed_changes()
    {
        var feed = ChinaMoneyClient.ParseFeed(Feed);
        Assert.Equal(6, feed.Records.Count);
        Assert.Equal(8, feed.RawRecordCount);
        Assert.Equal(1, feed.DuplicateCount);
        // SourceTime is the newest underlying trade, not the server clock (16:10:59).
        Assert.Equal(new DateTime(2026, 12, 18, 16, 10, 58), feed.SourceTime);
        var a = feed.Records.Single(x => x.DefinedCode == "a");
        Assert.Equal(-2.25, a.YieldChangeBp);
        Assert.Equal(29.52, a.RemainingYears);
        var b = feed.Records.Single(x => x.DefinedCode == "b");
        Assert.Equal(0, b.YieldChangeBp);
        var d = feed.Records.Single(x => x.DefinedCode == "d");
        Assert.Equal(4.96, d.RemainingYears);
        Assert.Equal("4.96Y+5Y", d.TermText);
        Assert.Equal(51.0 / 365.0, feed.Records.Single(x => x.DefinedCode == "e").RemainingYears!.Value, 8);
        Assert.Null(feed.Records.Single(x => x.DefinedCode == "e").YieldChangeBp);
        Assert.Null(feed.Records.Single(x => x.DefinedCode == "f").LatestYieldPct);
    }

    [Theory]
    [InlineData("2.25", -2.25, -2.25)]
    [InlineData("0.00", 1.0, 0.0)]
    [InlineData("0.46", -0.46, -0.46)]
    [InlineData("---", null, null)]
    public void Signed_change_handles_zero_rounding_sentinel(string magnitude, double? signedNumber, double? expected)
    {
        Assert.Equal(expected, ChinaMoneyClient.ParseSignedYieldChange(magnitude, signedNumber));
    }
}

public class TaxonomyAndSeedTests
{
    private static RawBondRecord Raw(string name, string term = "2Y", double years = 2) =>
        new("x", "x", name, term, years, 2.0, -1.0, new DateTime(2026, 12, 18, 15, 0, 0));

    [Fact]
    public void Embedded_metadata_seed_loads_and_contains_documented_examples()
    {
        var store = new BondMetadataStore();
        Assert.True(store.Count >= 3700);
        var treasury = store.Get("aaaid00004");
        Assert.NotNull(treasury);
        Assert.Equal("国债", treasury!.BondType);
        Assert.Contains("财政部", treasury.Issuer);
        Assert.Equal("bfiddtpe3y", store.Get("bfiddtpe3y")!.DefinedCode);
        Assert.Equal("二级资本工具", store.Get("bfiddtpe3y")!.BondType);
    }

    [Fact]
    public void Classification_maps_rate_policy_banks_and_local_government_debt()
    {
        var treasury = BondTaxonomy.Classify(Raw("x"), new("x", "x", "国债", "中华人民共和国财政部", "", 2.0, "半年"));
        Assert.Equal(BondGroup.Rates, treasury.Group);
        Assert.Equal("treasury", treasury.RowKey);
        var cdb = BondTaxonomy.Classify(Raw("x"), new("x", "x", "政策性金融债", "国家开发银行", "", 2.5, "年"));
        Assert.Equal("cdb", cdb.RowKey);
        var adb = BondTaxonomy.Classify(Raw("x"), new("x", "x", "政策性金融债", "中国农业发展银行", "", 2.5, "年"));
        Assert.Equal("adb", adb.RowKey);
        var exim = BondTaxonomy.Classify(Raw("x"), new("x", "x", "政策性金融债", "中国进出口银行", "", 2.5, "年"));
        Assert.Equal("exim", exim.RowKey);
        var local = BondTaxonomy.Classify(Raw("x"), new("x", "x", "地方政府债", "某省财政厅", "", 2.5, "年"));
        Assert.Equal("local", local.RowKey);
        Assert.Equal("1–3年", local.TermBucket);
    }

    [Fact]
    public void Credit_matrix_separates_rated_unrated_and_bank_bonds()
    {
        var mtn = Raw("24某企业MTN001");
        var aaa = BondTaxonomy.Classify(mtn, new("x", "x", "中期票据", "某企业", "AAA", 2.5, "年"));
        Assert.Equal("mtn_aaa", aaa.RowKey);
        var aa = BondTaxonomy.Classify(mtn, new("x", "x", "中期票据", "某企业", "AA+", 2.5, "年"));
        Assert.Equal("mtn_aa", aa.RowKey);
        var missing = BondTaxonomy.Classify(mtn, new("x", "x", "中期票据", "某企业", "---", 2.5, "年"));
        Assert.Equal("mtn_na", missing.RowKey);
        var bank = BondTaxonomy.Classify(Raw("26某银行二级资本债01"), new("x", "x", "二级资本工具", "某银行股份有限公司", "AAA", 2.0, "年"));
        Assert.Equal("bank_bond", bank.RowKey);
        var cp = BondTaxonomy.Classify(Raw("26某SCP001", term: "180D", years: 180 / 365.0), new("x", "x", "超短期融资券", "某企业", "", null, "到期"));
        Assert.Equal("cp_ppn", cp.RowKey);
        Assert.Equal("≤1年", cp.TermBucket);
    }

    [Fact]
    public void Certificate_of_deposit_rows_follow_issuer_type()
    {
        var big = BondTaxonomy.Classify(Raw("26工商银行CD001"), new("x", "x", "同业存单", "中国工商银行股份有限公司", "", null, "到期"));
        Assert.Equal(BondGroup.NegotiableCd, big.Group);
        Assert.Equal("cd_big", big.RowKey);
        var joint = BondTaxonomy.Classify(Raw("26兴业银行CD001"), new("x", "x", "同业存单", "兴业银行股份有限公司", "", null, "到期"));
        Assert.Equal("cd_joint", joint.RowKey);
        var rural = BondTaxonomy.Classify(Raw("26某农商银行CD001"), new("x", "x", "同业存单", "某农村商业银行股份有限公司", "", null, "到期"));
        Assert.Equal("cd_rural", rural.RowKey);
        var city = BondTaxonomy.Classify(Raw("26宁波银行CD001"), new("x", "x", "同业存单", "宁波银行股份有限公司", "", null, "到期"));
        Assert.Equal("cd_city", city.RowKey);
    }
}

public class MarketAnalyzerTests
{
    private static BondQuote Quote(string code, double? bp, double? yield = 2.0, double years = 1, string? rating = "AAA")
    {
        var raw = new RawBondRecord(code, code, "26示例" + code, $"{years}Y", years, yield, bp, new DateTime(2026, 12, 18, 15, 0, 0));
        var meta = new BondMetadata(code, code, "中期票据", "示例公司", rating ?? "", 2.0, "年");
        return MarketAnalyzer.CreateQuote(raw, meta);
    }

    [Fact]
    public void Stats_exclude_no_quote_from_weather_denominator_and_keep_it_in_total()
    {
        var quotes = new[]
        {
            Quote("a", -5), Quote("b", 5), Quote("c", 0), Quote("d", null), Quote("e", -2, yield: null),
        };
        var s = MarketAnalyzer.Stats(quotes);
        Assert.Equal(5, s.TotalCount);
        Assert.Equal(3, s.ValidCount);
        Assert.Equal(1, s.UpCount);
        Assert.Equal(1, s.DownCount);
        Assert.Equal(1, s.FlatCount);
        Assert.Equal(2, s.NoQuoteCount);
        Assert.Equal(1.0 / 3, s.UpShare, 8);
        Assert.Equal(WeatherKind.Overcast, s.Weather);
        Assert.NotNull(s.MedianYieldChangeBp);
        Assert.NotNull(s.MedianEggs);
    }

    [Theory]
    [InlineData(0.80, 10, WeatherKind.Sunny)]
    [InlineData(0.79, 10, WeatherKind.PartlyCloudy)]
    [InlineData(0.50, 10, WeatherKind.PartlyCloudy)]
    [InlineData(0.49, 10, WeatherKind.Overcast)]
    [InlineData(0.30, 10, WeatherKind.Overcast)]
    [InlineData(0.29, 10, WeatherKind.Rainy)]
    [InlineData(0.00, 0, WeatherKind.Unknown)]
    public void Weather_thresholds_are_stable(double share, int count, WeatherKind expected) =>
        Assert.Equal(expected, MarketAnalyzer.WeatherFromShare(share, count));

    [Fact]
    public void Quote_direction_follows_yield_change_oppositely_and_contains_carry()
    {
        var up = Quote("up", -10, 2.0, 2.0);
        Assert.Equal(PriceDirection.Up, up.Direction);
        Assert.True(up.PriceReturnPct > 0);
        Assert.True(up.TotalReturnPct > up.PriceReturnPct);
        Assert.Equal(up.TotalReturnPct!.Value / 0.01, up.Eggs!.Value, 8);

        var down = Quote("down", 10, 2.0, 2.0);
        Assert.Equal(PriceDirection.Down, down.Direction);
        Assert.True(down.PriceReturnPct < 0);

        var flat = Quote("flat", 0, 2.0, 2.0);
        Assert.Equal(PriceDirection.Flat, flat.Direction);
        Assert.Equal(0, flat.PriceReturnPct);
        Assert.True(flat.TotalReturnPct > 0, "flat price still accrues one day of carry");
    }

    [Fact]
    public void Analysis_builds_three_categories_three_matrices_and_seven_estimates()
    {
        var snapshot = new MarketSnapshot(
            new DateTime(2026, 12, 18, 16, 0, 0), BeijingClock.Now, [Quote("a", -2), Quote("b", 3)], 2, 0);
        var analysis = MarketAnalyzer.Analyze(snapshot);
        Assert.Equal(3, analysis.Categories.Count);
        Assert.Equal(3, analysis.Sections.Count);
        Assert.Equal(7, analysis.EstimateGroups.Count);
        Assert.Equal(analysis.Bonds.Count, analysis.Categories.Sum(x => x.Stats.TotalCount));
        Assert.Equal(analysis.Bonds.Count(x => x.IsClassified), analysis.ClassifiedCount);
    }

    [Fact]
    public void Matrix_omits_other_rows_but_categories_still_include_them()
    {
        var otherRateRaw = new RawBondRecord("or", "or", "其他政策债", "5Y", 5, 2, -1, new DateTime(2026, 12, 18, 15, 0, 0));
        var otherRateMeta = new BondMetadata("or", "or", "政策性金融债", "某其他政策性银行", "", 2, "年");
        var otherCreditRaw = new RawBondRecord("oc", "oc", "某资产支持证券", "2Y", 2, 2, -1, new DateTime(2026, 12, 18, 15, 0, 0));
        var otherCreditMeta = new BondMetadata("oc", "oc", "资产支持证券", "某公司", "", 2, "年");
        var snapshot = new MarketSnapshot(new DateTime(2026, 12, 18, 16, 0, 0), BeijingClock.Now,
            [Quote("a", -2), MarketAnalyzer.CreateQuote(otherRateRaw, otherRateMeta), MarketAnalyzer.CreateQuote(otherCreditRaw, otherCreditMeta)], 3, 0);
        var analysis = MarketAnalyzer.Analyze(snapshot);
        var rates = analysis.Sections.Single(x => x.Key == "rates");
        var credit = analysis.Sections.Single(x => x.Key == "credit");
        Assert.Equal(6, rates.Rows.Count);
        Assert.Equal(5, credit.Rows.Count);
        Assert.DoesNotContain(rates.Rows, x => x.Label.Contains("其他利率债"));
        Assert.DoesNotContain(credit.Rows, x => x.Label.Contains("其他信用债"));
        Assert.Equal(3, analysis.Categories.Sum(x => x.Stats.TotalCount));
        var midLong = analysis.EstimateGroups.Single(x => x.Key == "rate_5_10");
        Assert.Equal("5–10年/7–10年", midLong.Subtitle);
        Assert.Null(midLong.ExtraLabel);
        Assert.Equal(7, analysis.EstimateGroups.Count);
    }

    [Fact]
    public void Fund_range_uses_coupon_duration_convexity_and_leverage_and_rounds_eggs_to_integers()
    {
        var quotes = new List<BondQuote>();
        foreach (var years in new[] { 6.5, 7.0, 7.5, 8.0 })
        {
            var code = "g" + years.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var raw = new RawBondRecord(code, code, "26国开债" + years, $"{years}Y", years, 2.0, 3.0,
                new DateTime(2026, 12, 18, 15, 0, 0));
            var meta = new BondMetadata(code, code, "政策性金融债", "国家开发银行", "", 2.0, "年");
            quotes.Add(MarketAnalyzer.CreateQuote(raw, meta));
        }

        var range = FundReturnModel.Calculate(quotes, BondGroup.Rates);
        Assert.NotNull(range);
        Assert.Equal("bond", range.BenchmarkSource);
        Assert.Equal(3.0, range.BenchmarkYieldChangeBp, 8);
        Assert.Equal(2.0 / 365.0, range.DailyCarryPct, 5);
        Assert.True(range.Convexity > 0);
        Assert.True(range.LowReturnPct < 0 && range.HighReturnPct < 0);
        Assert.InRange(range.LowReturnPct, -0.45, -0.15);
        Assert.InRange(range.HighReturnPct, -0.35, -0.12);
        Assert.Equal(range.LowReturnPct, Math.Min(range.LowReturnPct, range.HighReturnPct), 12);
        Assert.Equal(FundReturnModel.RoundEggs(range.LowReturnPct), range.LowEggs);
        Assert.Equal(FundReturnModel.RoundEggs(range.HighReturnPct), range.HighEggs);
        Assert.True(range.LowEggs < 0 && range.HighEggs < 0);
        Assert.True(range.HighEggs > range.LowEggs, "duration/leverage uncertainty should make a non-degenerate integer range");
        Assert.InRange(range.LowEggs, -49, -12);
        Assert.InRange(range.HighEggs, -35, -10);
        Assert.Equal(1.4, range.MaxLeverage, 8);
        Assert.True(range.EffectiveDurationHigh > range.DurationHigh);
    }

    [Fact]
    public void Fund_model_prefers_official_curve_shift_and_maps_it_by_remaining_maturity()
    {
        var quotes = new List<BondQuote>();
        foreach (var years in new[] { 6.5, 7.0, 7.5, 8.0 })
        {
            var code = "cv" + years.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var raw = new RawBondRecord(code, code, "26国开债" + years, $"{years}Y", years, 2.0, 3.0,
                new DateTime(2026, 12, 18, 15, 0, 0));
            var meta = new BondMetadata(code, code, "政策性金融债", "国家开发银行", "", 2.0, "年");
            quotes.Add(MarketAnalyzer.CreateQuote(raw, meta));
        }
        var curves = new YieldCurveShiftSet
        {
            AsOfDate = new DateTime(2026, 12, 18),
            PreviousDate = new DateTime(2026, 12, 17),
            Curves =
            {
                [YieldCurveKeys.Cdb] = [new(6.5, 4.0), new(8.0, 5.0)],
                [YieldCurveKeys.Treasury] = [new(1.0, 0.0), new(30.0, 1.0)],
                [YieldCurveKeys.MtnAaa] = [new(1.0, 2.0), new(10.0, 4.0)],
                [YieldCurveKeys.Ncd] = [new(0.25, 0.0), new(1.0, 0.25)],
            },
        };
        Assert.Equal(4.333333333, curves.ShiftAt(YieldCurveKeys.Cdb, 7.0)!.Value, 6);
        Assert.Equal(4.0, curves.ShiftAt(YieldCurveKeys.Cdb, 2.0)!.Value, 8);

        var range = FundReturnModel.Calculate(quotes, BondGroup.Rates, curves);
        Assert.NotNull(range);
        Assert.Equal("curve", range.BenchmarkSource);
        // All four bonds are 6.5-8y, so their duration-weighted curve shift is 4.5bp,
        // not the 3.0bp quoted bond-level change.
        Assert.InRange(range.BenchmarkYieldChangeBp, 4.44, 4.60);
        Assert.True(range.LowEggs < -15 && range.HighEggs < 0);
    }

    [Fact]
    public void Egg_rounding_has_no_decimal_places_and_rounds_half_away_from_zero()
    {
        Assert.Equal(1, FundReturnModel.RoundEggs(0.005));   // +0.50 egg -> 1
        Assert.Equal(-1, FundReturnModel.RoundEggs(-0.005)); // -0.50 egg -> -1
        Assert.Equal(2, FundReturnModel.RoundEggs(0.015));
        Assert.Equal(0, FundReturnModel.RoundEggs(0.0049));
        Assert.True(FundReturnModel.Calculate([], BondGroup.Rates) is null);
    }

}

public class EstimateCutoffPolicyTests
{
    // 2026-12-18 is a Friday, 2026-12-19 is a Saturday.
    private static readonly DateTime FridayBefore = new(2026, 12, 18, 16, 59, 0);
    private static readonly DateTime FridayAfter = new(2026, 12, 18, 17, 1, 0);
    private static readonly DateTime Saturday = new(2026, 12, 19, 10, 0, 0);

    [Fact]
    public void Before_17_on_a_weekday_accepts_only_todays_live_snapshot()
    {
        Assert.True(EstimateCutoffPolicy.ShouldReplace(FridayBefore, new DateTime(2026, 12, 18, 16, 58, 0), new DateTime(2026, 12, 18, 16, 55, 0)));
        Assert.True(EstimateCutoffPolicy.ShouldReplace(FridayBefore, new DateTime(2026, 12, 18, 9, 40, 0), new DateTime(2026, 12, 17, 16, 59, 0)));
        Assert.False(EstimateCutoffPolicy.ShouldReplace(FridayBefore, new DateTime(2026, 12, 17, 16, 59, 0), new DateTime(2026, 12, 17, 16, 59, 0)));
        Assert.True(EstimateCutoffPolicy.ShouldReplace(FridayBefore, new DateTime(2026, 12, 17, 16, 59, 0), null));
    }

    [Fact]
    public void After_17_freezes_todays_estimate_but_can_seed_an_older_or_missing_one_once()
    {
        Assert.False(EstimateCutoffPolicy.ShouldReplace(FridayAfter, new DateTime(2026, 12, 18, 17, 30, 0), new DateTime(2026, 12, 18, 16, 59, 0)));
        Assert.False(EstimateCutoffPolicy.ShouldReplace(FridayAfter, new DateTime(2026, 12, 18, 17, 30, 0), new DateTime(2026, 12, 18, 17, 1, 0)));
        Assert.True(EstimateCutoffPolicy.ShouldReplace(FridayAfter, new DateTime(2026, 12, 18, 17, 30, 0), new DateTime(2026, 12, 17, 16, 59, 0)));
        Assert.True(EstimateCutoffPolicy.ShouldReplace(FridayAfter, new DateTime(2026, 12, 18, 17, 30, 0), null));
        Assert.False(EstimateCutoffPolicy.ShouldReplace(FridayAfter, new DateTime(2026, 12, 17, 19, 0, 0), new DateTime(2026, 12, 17, 19, 0, 0)));
    }

    [Fact]
    public void Weekend_never_replaces_an_existing_estimate()
    {
        Assert.False(EstimateCutoffPolicy.ShouldReplace(Saturday, new DateTime(2026, 12, 19, 9, 30, 0), new DateTime(2026, 12, 18, 16, 59, 0)));
        Assert.False(EstimateCutoffPolicy.ShouldReplace(Saturday, new DateTime(2026, 12, 18, 16, 59, 0), new DateTime(2026, 12, 18, 16, 58, 0)));
        Assert.True(EstimateCutoffPolicy.ShouldReplace(Saturday, new DateTime(2026, 12, 18, 16, 59, 0), null));
        Assert.Equal("休息日不更新", EstimateCutoffPolicy.StatusText(Saturday, new DateTime(2026, 12, 18, 16, 59, 0)));
    }

    [Fact]
    public void StatusText_explains_live_frozen_and_waiting_states()
    {
        Assert.Equal("实时更新 · 17:00 截止",
            EstimateCutoffPolicy.StatusText(FridayBefore, new DateTime(2026, 12, 18, 16, 58, 0), new DateTime(2026, 12, 18, 16, 58, 0)));
        Assert.Equal("已按 17:00 口径冻结",
            EstimateCutoffPolicy.StatusText(FridayAfter, new DateTime(2026, 12, 18, 16, 59, 0), new DateTime(2026, 12, 18, 17, 10, 0)));
        Assert.Equal("等待今日行情 · 沿用上一交易日",
            EstimateCutoffPolicy.StatusText(FridayBefore, new DateTime(2026, 12, 17, 16, 59, 0), new DateTime(2026, 12, 17, 16, 59, 0)));
        Assert.Equal("等待估算快照", EstimateCutoffPolicy.StatusText(FridayBefore, null));
    }
}

public class IndexAnalyticsTests
{
    private static IReadOnlyList<IndexPoint> P(params double[] closes) =>
        closes.Select((c, i) => new IndexPoint(new DateTime(2026, 1, 2).AddDays(i), c)).ToList();

    [Fact]
    public void Daily_returns_eggs_and_slice_are_computed_from_closes()
    {
        var series = new IndexSeries
        {
            BenchmarkId = "x", DisplayName = "x", SourceId = "x",
            Points = P(100, 101, 100.5),
        };
        var daily = IndexAnalytics.BuildDailySeries(series);
        Assert.Null(daily[0].DailyReturnPct);
        Assert.Equal(1.0, daily[1].DailyReturnPct!.Value, 8);
        Assert.Equal(100.0, daily[1].Eggs!.Value, 8);
        Assert.Equal(-0.4950495, daily[2].DailyReturnPct!.Value, 5);
        var sliced = IndexAnalytics.SliceDaily(daily, daily[1].Date);
        Assert.Equal(2, sliced.Count);
        Assert.Equal(0, sliced[0].CumulativeReturnPct!.Value, 8);
        Assert.Equal(-0.5 / 101 * 100, sliced[1].CumulativeReturnPct!.Value, 6);
    }

    [Fact]
    public void Drawdown_finds_peak_trough_recovery_and_threshold_dates()
    {
        var report = IndexAnalytics.AnalyzeDrawdown(P(100, 120, 110, 90, 95, 100, 121, 115, 125), 10);
        var e = Assert.Single(report.Episodes);
        Assert.Equal(new DateTime(2026, 1, 3), e.PeakDate);
        Assert.Equal(new DateTime(2026, 1, 5), e.StartDate);
        Assert.Equal(new DateTime(2026, 1, 7), e.EndDate);
        Assert.Equal(new DateTime(2026, 1, 5), e.TroughDate);
        Assert.Equal(new DateTime(2026, 1, 8), e.RecoveryDate);
        Assert.Equal(25, e.MaxDrawdownPct, 8);
        Assert.Equal(5, e.PeakToRecoveryTradingDays);
        Assert.Equal(3, e.DaysBelowThreshold);
        Assert.False(e.IsOngoing);
        Assert.Equal(0, report.CurrentDrawdownPct, 8);
        Assert.Equal(5, report.MaxUnderwaterTradingDays);
        Assert.Same(e, report.DeepestEpisode);
    }

    [Fact]
    public void Ongoing_drawdown_is_kept_with_null_recovery_and_counted_from_peak()
    {
        var report = IndexAnalytics.AnalyzeDrawdown(P(100, 110, 99, 105), 5);
        var e = Assert.Single(report.Episodes);
        Assert.True(e.IsOngoing);
        Assert.Null(e.RecoveryDate);
        Assert.Equal(new DateTime(2026, 1, 4), e.StartDate);
        Assert.Equal(new DateTime(2026, 1, 4), e.EndDate);
        Assert.Equal(10, e.MaxDrawdownPct, 8);
        Assert.Equal(1, e.DaysBelowThreshold);
        Assert.Equal(-4.5454545, report.CurrentDrawdownPct, 5);
        Assert.Equal(new DateTime(2026, 1, 3), report.CurrentPeakDate);
        Assert.Equal(2, report.MaxUnderwaterTradingDays);
    }

    [Fact]
    public void Multiple_episodes_are_numbered_and_threshold_includes_equality()
    {
        var report = IndexAnalytics.AnalyzeDrawdown(P(100, 120, 105, 121, 130, 110, 132), 12.5);
        Assert.Equal(2, report.Episodes.Count);
        Assert.Equal(new[] { 1, 2 }, report.Episodes.Select(x => x.Number));
        Assert.Equal(12.5, report.Episodes[0].MaxDrawdownPct, 6);
        Assert.Equal(15.384615, report.Episodes[1].MaxDrawdownPct, 5);
        Assert.Equal(0, report.CurrentDrawdownPct, 8);

        var equality = IndexAnalytics.AnalyzeDrawdown(P(100, 90), 10);
        Assert.Single(equality.Episodes);
    }

    [Fact]
    public void Threshold_above_all_drawdowns_returns_no_episodes_and_invalid_threshold_throws()
    {
        var report = IndexAnalytics.AnalyzeDrawdown(P(100, 120, 110, 90, 100, 121), 50);
        Assert.Empty(report.Episodes);
        Assert.Null(report.DeepestEpisode);
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexAnalytics.AnalyzeDrawdown(P(100, 90), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexAnalytics.AnalyzeDrawdown(P(100, 90), double.NaN));
    }

    [Fact]
    public void Real_index_json_uses_Beijing_midnight_and_sorted_unique_dates()
    {
        var day1 = new DateTimeOffset(2026, 12, 15, 16, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var day2 = new DateTimeOffset(2026, 12, 16, 16, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var day3 = new DateTimeOffset(2026, 12, 17, 16, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var json = $$"""{"CFZS_00":{"{{day3}}":101.2,"{{day1}}":100.1,"{{day2}}":100.8},"name":"x","dqcName":{},"dqcList":[]}""";
        using var doc = JsonDocument.Parse(json);
        var points = ChinaBondClient.ParseSeries(doc.RootElement);
        Assert.Equal(3, points.Count);
        Assert.Equal(new DateTime(2026, 12, 16), points[0].Date);
        Assert.Equal(new DateTime(2026, 12, 18), points[2].Date);
        Assert.Equal(101.2, points[2].Close, 8);
    }

    [Fact]
    public void Yield_curve_json_parses_tenor_yield_pairs_and_shift_interpolation()
    {
        const string json = """[{"ycDefName":"中债国开债收益率曲线","seriesData":[[2.0,1.64],[1.0,1.50],[0.5,1.30],[30.0,2.20]]}]""";
        using var doc = JsonDocument.Parse(json);
        var points = ChinaBondClient.ParseCurvePoints(doc.RootElement);
        Assert.Equal(new[] { 0.5, 1.0, 2.0, 30.0 }, points.Select(x => x.Years).ToArray());
        Assert.Equal(1.64, points[2].YieldPct, 8);

        var set = new YieldCurveShiftSet
        {
            AsOfDate = new DateTime(2026, 12, 18),
            PreviousDate = new DateTime(2026, 12, 17),
            Curves = { [YieldCurveKeys.Cdb] = [new(1.0, 0.5), new(3.0, 2.0), new(5.0, 3.0)] },
        };
        Assert.Equal(1.25, set.ShiftAt(YieldCurveKeys.Cdb, 2.0)!.Value, 8);
        Assert.Equal(0.5, set.ShiftAt(YieldCurveKeys.Cdb, 0.1)!.Value, 8);
        Assert.Null(set.ShiftAt(YieldCurveKeys.Ncd, 1.0));
    }

    [Fact]
    public void Yield_curve_history_json_parses_multiple_worktimes()
    {
        const string json = """
            [
              {"worktime":"2026-12-17","seriesData":[[1.0,1.40],[2.0,1.50]]},
              {"worktime":"2026-12-18","seriesData":[[1.0,1.55],[2.0,1.62],[3.0,1.70]]}
            ]
            """;
        using var doc = JsonDocument.Parse(json);
        var days = ChinaBondClient.ParseCurveHistory(doc.RootElement);
        Assert.Equal(2, days.Count);
        Assert.Equal(new DateTime(2026, 12, 17), days[0].Date);
        Assert.Equal(new DateTime(2026, 12, 18), days[1].Date);
        Assert.Equal(3, days[1].Points.Count);
        Assert.Equal(1.62, days[1].Points[1].YieldPct, 8);
    }

    [Fact]
    public void Ten_year_treasury_yield_html_parses_date_and_10y_column()
    {
        const string html = """
            <table>
              <tr><td>曲线名称</td><td>日期</td><td>3月</td><td>6月</td><td>1年</td><td>3年</td><td>5年</td><td>7年</td><td>10年</td><td>30年</td></tr>
              <tr>
                <td style="text-align:left">中债国债收益率曲线</td><td>2026-12-18</td>
                <td></td><td></td><td></td><td></td><td></td><td></td><td>1.8442</td><td></td>
              </tr>
              <tr>
                <td style="text-align:left">中债国债收益率曲线</td><td>2026-12-17</td>
                <td></td><td></td><td></td><td></td><td></td><td></td><td>1.8288</td><td></td>
              </tr>
            </table>
            """;
        var points = ChinaBondClient.ParseTenYearYieldHistory(html);
        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2026, 12, 17), points[0].Date);
        Assert.Equal(1.8288, points[0].YieldPct, 8);
        Assert.Equal(1.8442, points[1].YieldPct, 8);
    }
}

public class ValuationAnalyticsTests
{
    private static readonly DateTime Start = new(2020, 1, 1);

    private static List<CurveYieldPoint> BuildSeries(int count, Func<double, double> value)
    {
        var list = new List<CurveYieldPoint>(count);
        for (var i = 0; i < count; i++)
            list.Add(new CurveYieldPoint(Start.AddDays(i), value(i / (double)(count - 1))));
        return list;
    }

    [Fact]
    public void Percentile_rank_uses_midrank_on_ties()
    {
        Assert.Equal(37.5, ValuationAnalytics.PercentileRank([1, 2, 3, 4], 2), 8);
        Assert.Equal(87.5, ValuationAnalytics.PercentileRank([1, 2, 3, 4], 4), 8);
        Assert.Equal(0, ValuationAnalytics.PercentileRank([1, 2, 3, 4], 0), 8);
        Assert.Equal(50, ValuationAnalytics.PercentileRank([2, 2, 2, 2], 2), 8);
        Assert.True(double.IsNaN(ValuationAnalytics.PercentileRank([], 1)));
    }

    [Fact]
    public void Thermometer_is_hot_when_yields_fall_and_spreads_tighten()
    {
        const int count = 2200;
        var y10 = BuildSeries(count, t => 3.4 - 1.8 * t);          // 3.4% -> 1.6%
        var y1 = BuildSeries(count, t => 2.6 - 1.1 * t);           // spread 0.8% -> 0.1%
        var y5 = BuildSeries(count, t => 3.1 - 1.5 * t);
        var aaa5 = BuildSeries(count, t => 3.1 - 1.5 * t + (1.1 - 0.8 * t)); // credit 1.1% -> 0.3%
        var result = ValuationAnalytics.AnalyzeThermometer(y10, y1, y5, aaa5);
        Assert.True(result.HasScore);
        Assert.Equal(Start.AddDays(count - 1), result.AsOfDate);
        Assert.Equal(3, result.Components.Count);
        Assert.InRange(result.Score!.Value, 88, 100);
        Assert.Equal(ValuationZone.Overheated, ValuationAnalytics.ZoneForTemperature(result.Score.Value));
        Assert.Equal(1.0, result.Components.Sum(x => x.EffectiveWeight), 8);
        Assert.Equal(ValuationAnalytics.YieldLevelWeight / (1 - ValuationAnalytics.EquityBondWeight),
            result.Find(ValuationKeys.YieldLevel)!.EffectiveWeight, 8);
        Assert.Equal(1.6, result.Find(ValuationKeys.YieldLevel)!.Value, 6);
        Assert.Equal(0.3, result.Find(ValuationKeys.CreditSpread)!.Value, 6);
    }

    [Fact]
    public void Thermometer_adds_equity_bond_ratio_component_and_history()
    {
        const int count = 3000; // more than eight years of daily data
        var y10 = BuildSeries(count, t => 3.4 - 1.4 * t);
        var y1 = BuildSeries(count, t => 2.4 - 0.6 * t);
        var y5 = BuildSeries(count, t => 3.0 - 0.9 * t);
        var aaa5 = BuildSeries(count, t => 3.0 - 0.9 * t + (0.8 - 0.4 * t));
        var equity = new List<EquityValuationPoint>(count);
        for (var i = 0; i < count; i++)
            equity.Add(new EquityValuationPoint(Start.AddDays(i), 4000, 14.0 - 4.0 * (i / (double)(count - 1))));

        var result = ValuationAnalytics.AnalyzeThermometer(y10, y1, y5, aaa5, equity);
        Assert.True(result.HasScore);
        Assert.Equal(4, result.Components.Count);
        var ratio = result.Find(ValuationKeys.EquityBondRatio);
        Assert.NotNull(ratio);
        Assert.Equal(ValuationAnalytics.EquityBondWeight, ratio!.EffectiveWeight, 8);
        Assert.Equal(0.35, ValuationAnalytics.YieldLevelWeight, 8);
        Assert.Equal(0.20, ValuationAnalytics.TermSpreadWeight, 8);
        Assert.Equal(0.25, ValuationAnalytics.CreditSpreadWeight, 8);
        Assert.True(ratio.HeatScore > 95); // ratio rose steadily -> equities cheap vs bonds -> bonds hot
        Assert.Equal(100.0 / 10.0 / (3.4 - 1.4), ratio.Value, 6);

        var history = ValuationAnalytics.AnalyzeThermometerHistory(y10, y1, y5, aaa5, equity);
        Assert.True(history.Count > 500);
        Assert.Equal(Start.AddDays(count - 1), history[^1].Date);
        Assert.Equal(result.Score!.Value, history[^1].Score, 6);
        // History only starts once every component has a full five-year look-back.
        Assert.True((history[0].Date - Start).TotalDays >= 365 * 5 - 25);
        Assert.InRange(history[0].Score, 85, 100);
    }

    [Fact]
    public void Thermometer_history_is_empty_without_enough_overlap()
    {
        var y10 = BuildSeries(1500, t => 3.0 - 1.0 * t);
        var equity = new List<EquityValuationPoint>();
        for (var i = 0; i < 1500; i++) equity.Add(new EquityValuationPoint(Start.AddDays(i), 4000, 12));
        Assert.Empty(ValuationAnalytics.AnalyzeThermometerHistory(y10, [], [], [], equity));
    }

    [Fact]
    public void Thermometer_is_frozen_when_yields_rise_and_spreads_widen()
    {
        const int count = 2200;
        var y10 = BuildSeries(count, t => 1.8 + 1.6 * t);
        var y1 = BuildSeries(count, t => 1.5 + 0.9 * t);
        var y5 = BuildSeries(count, t => 1.7 + 1.2 * t);
        var aaa5 = BuildSeries(count, t => 1.7 + 1.2 * t + (0.3 + 0.7 * t));
        var result = ValuationAnalytics.AnalyzeThermometer(y10, y1, y5, aaa5);
        Assert.True(result.HasScore);
        Assert.InRange(result.Score!.Value, 0, 12);
        Assert.Equal(ValuationZone.Frozen, ValuationAnalytics.ZoneForTemperature(result.Score.Value));
    }

    [Fact]
    public void Thermometer_renormalizes_weights_when_components_are_missing()
    {
        var y10 = BuildSeries(1500, t => 3.0 - 1.0 * t);
        var onlyLevel = ValuationAnalytics.AnalyzeThermometer(y10, [], [], []);
        Assert.True(onlyLevel.HasScore);
        var component = Assert.Single(onlyLevel.Components);
        Assert.Equal(ValuationKeys.YieldLevel, component.Key);
        Assert.Equal(1.0, component.EffectiveWeight, 8);
        Assert.Equal(component.HeatScore, onlyLevel.Score!.Value, 8);
        Assert.True(component.HeatScore > 95);

        var empty = ValuationAnalytics.AnalyzeThermometer([], [], [], []);
        Assert.False(empty.HasScore);
        Assert.Empty(empty.Components);
    }

    [Fact]
    public void Thermometer_ignores_stale_component_series()
    {
        const int count = 1500;
        var y10 = BuildSeries(count, t => 3.0 - 1.0 * t);
        var staleY1 = BuildSeries(count, t => 2.0 - 0.5 * t);
        var stale = staleY1.Select(p => p with { Date = p.Date.AddDays(-30) }).ToList();
        var result = ValuationAnalytics.AnalyzeThermometer(y10, stale, [], []);
        Assert.True(result.HasScore);
        Assert.Null(result.Find(ValuationKeys.TermSpread));
        Assert.Single(result.Components);
    }

    [Fact]
    public void Equity_bond_spread_uses_earnings_yield_minus_ten_year_yield()
    {
        const int count = 2200;
        var yields = BuildSeries(count, t => 3.2 - 1.7 * t); // latest 1.5%
        var equity = new List<EquityValuationPoint>();
        for (var i = 0; i < count; i++)
        {
            var pe = 10.0 + 2.5 * (i / (double)(count - 1)); // latest 12.5
            equity.Add(new EquityValuationPoint(Start.AddDays(i), 4000 + i, pe));
        }
        var report = ValuationAnalytics.AnalyzeEquityBond(equity, yields);
        Assert.True(report.HasData);
        Assert.Equal(Start.AddDays(count - 1), report.AsOfDate);
        Assert.Equal(12.5, report.Pe, 8);
        Assert.Equal(8.0, report.EarningsYieldPct, 8);
        Assert.Equal(1.5, report.BondYieldPct, 8);
        Assert.Equal(6.5, report.SpreadPct, 8);
        Assert.Equal(8.0 / 1.5, report.Ratio, 8);
        Assert.Equal(count, report.Points.Count);
        var expectedPct = ValuationAnalytics.PercentileRank(report.Points.Select(p => p.SpreadPct).ToList(), report.SpreadPct);
        Assert.Equal(expectedPct, report.SpreadPercentile!.Value, 8);
        Assert.Equal(report.Points.Min(p => p.SpreadPct), report.WindowMinSpread!.Value, 8);
        Assert.Equal(report.Points.Max(p => p.SpreadPct), report.WindowMaxSpread!.Value, 8);
        Assert.Equal(count, report.WindowSampleCount);

        var shortWindow = ValuationAnalytics.AnalyzeEquityBond(equity, yields, 2);
        Assert.True(shortWindow.WindowSampleCount < count);
        Assert.True(shortWindow.WindowSampleCount > 365);
        Assert.True(shortWindow.SpreadPercentile is not null);
    }

    [Fact]
    public void Equity_bond_carries_yield_forward_and_skips_stale_rows()
    {
        var yields = new List<CurveYieldPoint>
        {
            new(new DateTime(2026, 1, 2), 1.80),
            new(new DateTime(2026, 1, 5), 1.75),
        };
        var equity = new List<EquityValuationPoint>
        {
            new(new DateTime(2026, 1, 5), 4000, 12.0),
            new(new DateTime(2026, 1, 9), 4010, 12.5),   // 4 days after last yield: carried forward
            new(new DateTime(2026, 2, 10), 4020, 12.0),  // stale yield: skipped
            new(new DateTime(2026, 2, 11), 4030, null),  // missing PE: skipped
            new(new DateTime(2026, 2, 12), 4040, 0),     // invalid PE: skipped
        };
        var report = ValuationAnalytics.AnalyzeEquityBond(equity, yields);
        Assert.Equal(2, report.Points.Count);
        Assert.All(report.Points, p => Assert.Equal(1.75, p.BondYieldPct, 8));
        Assert.Equal(new DateTime(2026, 1, 9), report.AsOfDate);
        Assert.Null(report.SpreadPercentile); // too few samples

        var empty = ValuationAnalytics.AnalyzeEquityBond([], yields);
        Assert.False(empty.HasData);
    }

    [Fact]
    public void Zone_boundaries_are_stable()
    {
        Assert.Equal(ValuationZone.Frozen, ValuationAnalytics.ZoneForTemperature(19.99));
        Assert.Equal(ValuationZone.Cool, ValuationAnalytics.ZoneForTemperature(20));
        Assert.Equal(ValuationZone.Neutral, ValuationAnalytics.ZoneForTemperature(40));
        Assert.Equal(ValuationZone.Warm, ValuationAnalytics.ZoneForTemperature(60));
        Assert.Equal(ValuationZone.Overheated, ValuationAnalytics.ZoneForTemperature(80));
        Assert.Equal(EquityBondZone.EquityAttractive, ValuationAnalytics.ZoneForEquityBond(80));
        Assert.Equal(EquityBondZone.EquityLean, ValuationAnalytics.ZoneForEquityBond(60));
        Assert.Equal(EquityBondZone.Balanced, ValuationAnalytics.ZoneForEquityBond(40));
        Assert.Equal(EquityBondZone.BondLean, ValuationAnalytics.ZoneForEquityBond(20));
        Assert.Equal(EquityBondZone.BondAttractive, ValuationAnalytics.ZoneForEquityBond(19.99));
    }

    [Fact]
    public void Curve_history_html_parses_any_filled_tenor_column()
    {
        const string html = """
            <table>
              <tr><td>曲线名称</td><td>日期</td><td>3月</td><td>6月</td><td>1年</td><td>3年</td><td>5年</td><td>7年</td><td>10年</td><td>30年</td></tr>
              <tr><td>中债国债收益率曲线</td><td>2026-12-18</td><td></td><td></td><td>1.0444</td><td></td><td></td><td></td><td></td><td></td></tr>
              <tr><td>中债中短期票据收益率曲线(AAA)</td><td>2026-12-17</td><td></td><td></td><td></td><td></td><td>1.7749</td><td></td><td></td><td></td></tr>
              <tr><td>中债国债收益率曲线</td><td>2026-12-16</td><td></td><td></td><td></td><td></td><td></td><td></td><td></td><td></td></tr>
            </table>
            """;
        var points = ChinaBondClient.ParseYieldHistoryHtml(html);
        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2026, 12, 17), points[0].Date);
        Assert.Equal(1.7749, points[0].YieldPct, 8);
        Assert.Equal(new DateTime(2026, 12, 18), points[1].Date);
        Assert.Equal(1.0444, points[1].YieldPct, 8);
    }

    [Fact]
    public void Csindex_perf_json_parses_close_and_pe()
    {
        const string json = """
            {"code":"200","msg":"Success","data":[
              {"tradeDate":"20261218","close":3990.7,"peg":13.17},
              {"tradeDate":"20261217","close":3992.1,"peg":null},
              {"tradeDate":"20261216","close":3988.0,"peg":0},
              {"tradeDate":"bad","close":3988.0,"peg":13.0},
              {"tradeDate":"20261215","close":0,"peg":13.0}
            ]}
            """;
        using var doc = JsonDocument.Parse(json);
        var points = CsIndexClient.ParseIndexPerf(doc.RootElement);
        Assert.Equal(3, points.Count);
        Assert.Equal(new DateTime(2026, 12, 16), points[0].Date);
        Assert.Null(points[0].Pe);
        Assert.Equal(new DateTime(2026, 12, 18), points[2].Date);
        Assert.Equal(13.17, points[2].Pe!.Value, 8);
        Assert.Equal(3990.7, points[2].Close, 8);
    }
}
