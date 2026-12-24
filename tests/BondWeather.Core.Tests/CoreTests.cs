using System.Net;
using System.Text;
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
        Assert.Equal(0.30, ValuationAnalytics.YieldLevelWeight, 8);
        Assert.Equal(0.20, ValuationAnalytics.TermSpreadWeight, 8);
        Assert.Equal(0.20, ValuationAnalytics.CreditSpreadWeight, 8);
        Assert.Equal(0.30, ValuationAnalytics.EquityBondWeight, 8);
        Assert.Equal(1.0, ValuationAnalytics.YieldLevelWeight + ValuationAnalytics.TermSpreadWeight
            + ValuationAnalytics.CreditSpreadWeight + ValuationAnalytics.EquityBondWeight, 8);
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

public class DividendIndexTests
{
    [Fact]
    public void Catalog_lists_the_six_dividend_indices_in_display_order()
    {
        Assert.Equal(
            ["H30269", "931446", "930955", "SPCLLHCP", "932422", "HSSCSOY"],
            DividendIndexCatalog.All.Select(x => x.Code).ToArray());
        Assert.Equal(6, DividendIndexCatalog.All.Select(x => x.Id).Distinct().Count());
        Assert.Equal("中证红利低波", DividendIndexCatalog.Get("h30269").Name);
        Assert.Equal("标普红利低波50", DividendIndexCatalog.Get("spcllhcp").Name);
        Assert.Equal(DividendIndexProvider.Cnbc, DividendIndexCatalog.Get("spcllhcp").Provider);
        Assert.Equal(".HSSCSOY", DividendIndexCatalog.Get("hsscsoy").ProviderSymbol);
        Assert.Equal(DividendIndexProvider.CsIndex, DividendIndexCatalog.Get("931446").Provider);
        Assert.Throws<ArgumentException>(() => DividendIndexCatalog.Get("not_an_index"));
        // Intraday quote routing: five indices via Xueqiu, SPCLLHCP via CNBC.
        Assert.Equal(DividendQuoteProvider.Xueqiu, DividendIndexCatalog.Get("h30269").QuoteProvider);
        Assert.Equal("CSIH30269", DividendIndexCatalog.Get("h30269").QuoteSymbol);
        Assert.Equal("CSI932422", DividendIndexCatalog.Get("932422").QuoteSymbol);
        Assert.Equal("HKHSSCSOY", DividendIndexCatalog.Get("hsscsoy").QuoteSymbol);
        Assert.Equal(DividendQuoteProvider.CnbcQuote, DividendIndexCatalog.Get("spcllhcp").QuoteProvider);
        Assert.Equal(".SPCLLHCP", DividendIndexCatalog.Get("spcllhcp").QuoteSymbol);
        Assert.Equal(6, DividendIndexCatalog.All.Count(x => x.QuoteProvider != DividendQuoteProvider.None));
        // A-share indices close at 15:00 Beijing time; the Hang Seng index at 16:00.
        Assert.Equal(new TimeSpan(15, 0, 0), DividendIndexCatalog.Get("h30269").CloseTime);
        Assert.Equal(new TimeSpan(15, 0, 0), DividendIndexCatalog.Get("spcllhcp").CloseTime);
        Assert.Equal(new TimeSpan(15, 0, 0), DividendIndexCatalog.Get("932422").CloseTime);
        Assert.Equal(new TimeSpan(16, 0, 0), DividendIndexCatalog.Get("hsscsoy").CloseTime);
    }

    [Fact]
    public void Xueqiu_quote_json_parses_live_level_into_beijing_time()
    {
        const string json = """
            {"data":{"market":{"status":"交易中"},"quote":{"symbol":"CSIH30269","current":11176.0039,
             "percent":-0.91,"chg":-103.1661,"last_close":11279.17,"timestamp":1797833314000,
             "name":"红利低波"}},"error_code":0}
            """;
        using var doc = JsonDocument.Parse(json);
        var quote = DividendQuoteClient.ParseXueqiuQuote("h30269", doc.RootElement);
        Assert.NotNull(quote);
        Assert.Equal("h30269", quote!.IndexId);
        Assert.Equal(11176.0039, quote.Current, 8);
        Assert.Equal(11279.17, quote.PrevClose, 8);
        Assert.Equal(-0.91, quote.ChangePct, 8);
        Assert.Equal(new DateTime(2026, 12, 21, 14, 8, 34), quote.QuoteTime);
        Assert.Equal("雪球行情", quote.Source);

        // Missing percent falls back to current / previous close.
        const string jsonNoPct = """
            {"data":{"quote":{"current":"11000","last_close":"10000","timestamp":1797833314000}},"error_code":0}
            """;
        using var doc2 = JsonDocument.Parse(jsonNoPct);
        var computed = DividendQuoteClient.ParseXueqiuQuote("h30269", doc2.RootElement);
        Assert.NotNull(computed);
        Assert.Equal(10.0, computed!.ChangePct, 8);

        using var empty = JsonDocument.Parse("""{"data":{"quote":null},"error_code":0}""");
        Assert.Null(DividendQuoteClient.ParseXueqiuQuote("h30269", empty.RootElement));
        using var zero = JsonDocument.Parse("""{"data":{"quote":{"current":0,"last_close":100,"timestamp":1}}}""");
        Assert.Null(DividendQuoteClient.ParseXueqiuQuote("h30269", zero.RootElement));
    }

    [Fact]
    public void Cnbc_quote_json_parses_last_price_and_beijing_time()
    {
        const string json = """
            {"FormattedQuoteResult":{"FormattedQuote":[
              {"symbol":".SPCLLHCP","last":"--","previous_day_closing":"4,003.98","last_time":"2026-12-21T01:09:00.000-0500"},
              {"symbol":".SPCLLHCP","last":"3,961.25","change":"-42.73","change_pct":"-1.07%",
               "previous_day_closing":"4,003.98","last_time":"2026-12-21T01:09:00.000-0500","realTime":true}
            ]}}
            """;
        using var doc = JsonDocument.Parse(json);
        var quote = DividendQuoteClient.ParseCnbcQuote("spcllhcp", doc.RootElement);
        Assert.NotNull(quote);
        Assert.Equal(3961.25, quote!.Current, 8);
        Assert.Equal(4003.98, quote.PrevClose, 8);
        Assert.Equal(-1.07, quote.ChangePct, 8);
        Assert.Equal(new DateTime(2026, 12, 21, 14, 9, 0), quote.QuoteTime);
        Assert.Equal("CNBC 行情", quote.Source);

        using var missing = JsonDocument.Parse("""{"FormattedQuoteResult":{"FormattedQuote":[]}}""");
        Assert.Null(DividendQuoteClient.ParseCnbcQuote("spcllhcp", missing.RootElement));
    }

    [Fact]
    public void Xueqiu_minute_json_parses_intraday_points_and_previous_close()
    {
        const string json = """
            {"data":{"last_close":11279.17,"items":[
              {"timestamp":1797816660000,"current":11200.5},
              {"timestamp":1797816600000,"current":11190.0},
              {"timestamp":1797816600000,"current":11191.0},
              {"timestamp":1797816720000,"current":0},
              {"timestamp":1797816780000,"current":11210.25}
            ]}}
            """;
        using var doc = JsonDocument.Parse(json);
        var series = DividendQuoteClient.ParseXueqiuMinute("h30269", doc.RootElement);
        Assert.NotNull(series);
        Assert.Equal(11279.17, series!.PrevClose, 8);
        Assert.Equal(3, series.Points.Count);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 30, 0), series.Points[0].Time);
        Assert.Equal(11191.0, series.Points[0].Value, 8);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 31, 0), series.Points[1].Time);
        Assert.Equal(11200.5, series.Points[1].Value, 8);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 33, 0), series.Points[2].Time);
        Assert.Equal(new DateTime(2026, 12, 21), series.TradingDate);

        using var empty = JsonDocument.Parse("""{"data":{"last_close":100,"items":[]}}""");
        Assert.Null(DividendQuoteClient.ParseXueqiuMinute("h30269", empty.RootElement));
    }

    [Fact]
    public void Live_quote_overlays_the_last_daily_bar_or_appends_today()
    {
        var daily = new List<DividendIndexPoint>
        {
            new(new DateTime(2026, 12, 16), 11200),
            new(new DateTime(2026, 12, 17), 11233.1),
            new(new DateTime(2026, 12, 18), 11279.17),
        };
        var now = new DateTime(2026, 12, 21, 14, 10, 0);
        var live = new DividendQuote("h30269", 11176.0, 11279.17, -0.91,
            new DateTime(2026, 12, 21, 14, 8, 34), "雪球行情");

        Assert.True(DividendAnalytics.IsLiveQuote(live, now));
        var merged = DividendAnalytics.MergeLiveQuote(daily, live, now);
        Assert.Equal(4, merged.Count);
        Assert.Equal(new DateTime(2026, 12, 21), merged[^1].Date);
        Assert.Equal(11176.0, merged[^1].Close, 8);
        var summary = DividendAnalytics.Summarize(merged, "1y");
        Assert.Equal((11176.0 / 11279.17 - 1) * 100, summary.LatestDailyPct!.Value, 8);
        Assert.Equal(new DateTime(2026, 12, 21), summary.Bars[^1].Date);

        // Same-date quote replaces the last close instead of adding a duplicate bar.
        var sameDay = live with { QuoteTime = new DateTime(2026, 12, 18, 15, 0, 0) };
        var replaced = DividendAnalytics.MergeLiveQuote(daily, sameDay, new DateTime(2026, 12, 18, 20, 0, 0));
        Assert.Equal(3, replaced.Count);
        Assert.Equal(11176.0, replaced[^1].Close, 8);

        // Pre-open quote (today's date but before 09:30) and stale quotes are ignored.
        var preOpen = live with { QuoteTime = new DateTime(2026, 12, 21, 9, 5, 0) };
        Assert.False(DividendAnalytics.IsLiveQuote(preOpen, now));
        Assert.Equal(3, DividendAnalytics.MergeLiveQuote(daily, preOpen, now).Count);
        var stale = live with { QuoteTime = new DateTime(2026, 12, 17, 15, 0, 0) };
        Assert.Equal(3, DividendAnalytics.MergeLiveQuote(daily, stale, now).Count);
        Assert.False(DividendAnalytics.IsLiveQuote(live, new DateTime(2026, 12, 22, 10, 0, 0)));

        Assert.Equal(3, DividendAnalytics.MergeLiveQuote(daily, null, now).Count);
        Assert.Empty(DividendAnalytics.MergeLiveQuote([], live, now));
    }

    [Fact]
    public void Post_close_quotes_freeze_on_the_1500_close_and_are_no_longer_live()
    {
        var daily = new List<DividendIndexPoint>
        {
            new(new DateTime(2026, 12, 17), 11233.1),
            new(new DateTime(2026, 12, 18), 11279.17),
        };
        // After the close the source keeps stamping later times (15:27) on the quote
        // while the value stays at the 15:00 closing level.
        var afterClose = new DividendQuote("h30269", 11179.58, 11279.17, -0.88,
            new DateTime(2026, 12, 21, 15, 27, 9), "雪球行情");
        var now = new DateTime(2026, 12, 21, 15, 30, 0);

        Assert.False(DividendAnalytics.IsLiveQuote(afterClose, now));
        Assert.True(DividendAnalytics.IsCloseQuote(afterClose, now));
        Assert.True(DividendAnalytics.IsSessionQuote(afterClose, now));
        Assert.Equal(new DateTime(2026, 12, 21, 15, 0, 0), DividendAnalytics.QuoteStamp(afterClose));
        var merged = DividendAnalytics.MergeLiveQuote(daily, afterClose, now);
        Assert.Equal(3, merged.Count);
        Assert.Equal(new DateTime(2026, 12, 21), merged[^1].Date);
        Assert.Equal(11179.58, merged[^1].Close, 8);

        // At exactly 15:00 the quote already is the close, not a live quote, and a
        // stamp a few seconds past the close is clamped back to 15:00.
        var atClose = new DateTime(2026, 12, 21, 15, 0, 0);
        var stamped = afterClose with { QuoteTime = new DateTime(2026, 12, 21, 15, 0, 3) };
        Assert.False(DividendAnalytics.IsLiveQuote(stamped, atClose));
        Assert.True(DividendAnalytics.IsCloseQuote(stamped, atClose));
        Assert.Equal(new DateTime(2026, 12, 21, 15, 0, 0), DividendAnalytics.QuoteStamp(stamped));

        // One second before the close the quote is still live and keeps its own stamp.
        var beforeClose = new DateTime(2026, 12, 21, 14, 59, 59);
        var liveQuote = afterClose with { QuoteTime = new DateTime(2026, 12, 21, 14, 59, 30) };
        Assert.True(DividendAnalytics.IsLiveQuote(liveQuote, beforeClose));
        Assert.False(DividendAnalytics.IsCloseQuote(liveQuote, beforeClose));
        Assert.Equal(new DateTime(2026, 12, 21, 14, 59, 30), DividendAnalytics.QuoteStamp(liveQuote));

        // Pre-open and next-day quotes are neither live nor the close.
        Assert.False(DividendAnalytics.IsSessionQuote(afterClose, new DateTime(2026, 12, 21, 9, 0, 0)));
        Assert.False(DividendAnalytics.IsCloseQuote(afterClose, new DateTime(2026, 12, 22, 10, 0, 0)));

        // The Hang Seng index trades on HKEX until 16:00 Beijing time.
        var hk = DividendIndexCatalog.Get("hsscsoy");
        var hkQuote = new DividendQuote("hsscsoy", 4067.76, 4071.32, -0.09,
            new DateTime(2026, 12, 21, 15, 27, 18), "雪球行情");
        Assert.True(DividendAnalytics.IsLiveQuote(hkQuote, now, hk.CloseTime));
        Assert.False(DividendAnalytics.IsLiveQuote(hkQuote, now));
        Assert.Equal(new DateTime(2026, 12, 21, 15, 27, 18), DividendAnalytics.QuoteStamp(hkQuote, hk.CloseTime));
        var hkClosed = hkQuote with { QuoteTime = new DateTime(2026, 12, 21, 16, 5, 0) };
        var hkAfter = new DateTime(2026, 12, 21, 16, 10, 0);
        Assert.False(DividendAnalytics.IsLiveQuote(hkClosed, hkAfter, hk.CloseTime));
        Assert.True(DividendAnalytics.IsCloseQuote(hkClosed, hkAfter, hk.CloseTime));
        Assert.Equal(new DateTime(2026, 12, 21, 16, 0, 0), DividendAnalytics.QuoteStamp(hkClosed, hk.CloseTime));
    }

    [Fact]
    public void Quote_refresh_window_ends_shortly_after_each_market_close()
    {
        var aShare = DividendIndexCatalog.Get("h30269");
        var hk = DividendIndexCatalog.Get("hsscsoy");
        Assert.False(DividendAnalytics.IsQuoteRefreshDue(aShare, new DateTime(2026, 12, 21, 9, 29, 0)));
        Assert.True(DividendAnalytics.IsQuoteRefreshDue(aShare, new DateTime(2026, 12, 21, 9, 30, 0)));
        Assert.True(DividendAnalytics.IsQuoteRefreshDue(aShare, new DateTime(2026, 12, 21, 14, 59, 0)));
        // Two-minute settle window after 15:00 picks up the final closing print.
        Assert.True(DividendAnalytics.IsQuoteRefreshDue(aShare, new DateTime(2026, 12, 21, 15, 1, 0)));
        Assert.False(DividendAnalytics.IsQuoteRefreshDue(aShare, new DateTime(2026, 12, 21, 15, 2, 0)));
        Assert.False(DividendAnalytics.IsQuoteRefreshDue(aShare, new DateTime(2026, 12, 21, 20, 0, 0)));
        // The Hang Seng index keeps polling while HKEX is open (until 16:02).
        Assert.True(DividendAnalytics.IsQuoteRefreshDue(hk, new DateTime(2026, 12, 21, 15, 30, 0)));
        Assert.True(DividendAnalytics.IsQuoteRefreshDue(hk, new DateTime(2026, 12, 21, 16, 1, 0)));
        Assert.False(DividendAnalytics.IsQuoteRefreshDue(hk, new DateTime(2026, 12, 21, 16, 2, 0)));
    }

    [Fact]
    public void Cnbc_chart_json_parses_daily_closes_in_date_order()
    {
        const string json = """
            {"barData":{"companyName":"Hang Seng SCHK China Central SOEs High Dividend Yield Index",
             "priceBars":[
               {"close":"4071.3200","tradeTime":"20261218000000"},
               {"close":"4035.9700","tradeTime":"20261217000000"},
               {"close":"4035.9700","tradeTime":"20261217000000"},
               {"close":3995.14,"tradeTime":"20261216000000"},
               {"close":"0","tradeTime":"20261215000000"},
               {"close":"4000.00","tradeTime":"bad"},
               {"tradeTime":"20261214000000"},
               {"close":"4100.5000","tradeTime":"20261219000000"}
             ]},"requestDetails":{"symbol":".HSSCSOY"}}
            """;
        using var doc = JsonDocument.Parse(json);
        var points = DividendIndexClient.ParseCnbcChart(doc.RootElement);
        Assert.Equal(4, points.Count);
        Assert.Equal(new DateTime(2026, 12, 16), points[0].Date);
        Assert.Equal(3995.14, points[0].Close, 8);
        Assert.Equal(new DateTime(2026, 12, 17), points[1].Date);
        Assert.Equal(4035.97, points[1].Close, 8);
        Assert.Equal(new DateTime(2026, 12, 18), points[2].Date);
        Assert.Equal(4071.32, points[2].Close, 8);
        Assert.Equal(new DateTime(2026, 12, 19), points[3].Date);
        Assert.Equal(4100.50, points[3].Close, 8);
    }

    [Fact]
    public void Dividend_analytics_builds_daily_series_and_rebased_range_summary()
    {
        var points = new List<DividendIndexPoint>
        {
            new(new DateTime(2024, 1, 2), 100),
            new(new DateTime(2025, 1, 2), 110),
            new(new DateTime(2025, 6, 2), 121),
            new(new DateTime(2025, 6, 3), 0),          // invalid close ignored
            new(new DateTime(2026, 1, 5), 121),
            new(new DateTime(2026, 6, 1), 133.1),
        };
        var daily = DividendAnalytics.BuildDailySeries(points);
        Assert.Equal(5, daily.Count);
        Assert.Null(daily[0].DailyPct);
        Assert.Equal(10.0, daily[1].DailyPct!.Value, 8);
        Assert.Equal(33.1, daily[^1].CumulativePct!.Value, 8);

        var summary = DividendAnalytics.Summarize(points, "1y");
        Assert.True(summary.HasData);
        Assert.Equal(3, summary.TradingDays);
        Assert.Equal(new DateTime(2025, 6, 2), summary.Bars[0].Date);
        Assert.Equal(new DateTime(2026, 6, 1), summary.Bars[^1].Date);
        // Daily change of the first visible bar is still anchored to the prior close.
        Assert.Equal(10.0, summary.Bars[0].DailyPct!.Value, 8);
        Assert.Equal(0.0, summary.Bars[0].CumulativePct!.Value, 8);
        Assert.Equal(10.0, summary.PeriodReturnPct!.Value, 8);
        Assert.Equal(133.1, summary.PeriodHigh!.Value, 8);
        Assert.Equal(121.0, summary.PeriodLow!.Value, 8);
        Assert.Equal(2, summary.UpDays);
        Assert.Equal(0, summary.DownDays);
        Assert.Equal(10.0, summary.LatestDailyPct!.Value, 8);

        var all = DividendAnalytics.Summarize(points, "all");
        Assert.Equal(5, all.TradingDays);
        Assert.Equal(33.1, all.PeriodReturnPct!.Value, 8);
        var empty = DividendAnalytics.Summarize([], "1y");
        Assert.False(empty.HasData);
        Assert.Equal(0, empty.TradingDays);
        Assert.Null(empty.PeriodReturnPct);
        Assert.Equal(new DateTime(2025, 6, 1), DividendAnalytics.StartDateFor(new DateTime(2026, 6, 1), "1y"));
        Assert.Null(DividendAnalytics.StartDateFor(new DateTime(2026, 6, 1), "all"));
    }

    [Fact]
    public async Task Csindex_history_fetches_a_three_year_window_in_one_request()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"code":"200","data":[{"tradeDate":"20261218","close":11279.17},{"tradeDate":"20261217","close":11233.1},{"tradeDate":"20261216","close":11200.0}]}""",
                Encoding.UTF8, "application/json"),
        });
        using var http = new HttpClient(handler);
        var client = new CsIndexClient(http);

        var points = await client.GetIndexHistoryAsync("H30269", new DateTime(2023, 12, 21), new DateTime(2026, 12, 21));

        // One request per index: the dividend page asks for a single ~3-year window and
        // must not split it into multiple concurrent chunk requests.
        Assert.Equal(1, handler.Requests);
        Assert.NotNull(handler.LastUri);
        Assert.Contains("indexCode=H30269", handler.LastUri!.Query);
        Assert.Contains("startDate=20231221", handler.LastUri.Query);
        Assert.Contains("endDate=20261221", handler.LastUri.Query);
        Assert.Equal(3, points.Count);
        Assert.Equal(new DateTime(2026, 12, 18), points[^1].Date);
        Assert.Equal(11279.17, points[^1].Close, 8);
    }

    [Fact]
    public async Task Csindex_history_gives_up_immediately_when_the_endpoint_returns_403()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("<html>blocked</html>", Encoding.UTF8, "text/html"),
        });
        using var http = new HttpClient(handler);
        var client = new CsIndexClient(http);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.GetIndexHistoryAsync("H30269", new DateTime(2023, 12, 21), new DateTime(2026, 12, 21)));

        Assert.Equal(HttpStatusCode.Forbidden, ex.StatusCode);
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public void Dividend_range_start_supports_ten_years_and_all_history()
    {
        var last = new DateTime(2026, 12, 18);
        Assert.Equal(new DateTime(2016, 12, 18), DividendAnalytics.StartDateFor(last, "10y"));
        Assert.Equal(new DateTime(2021, 12, 18), DividendAnalytics.StartDateFor(last, "5y"));
        Assert.Equal(new DateTime(2023, 12, 18), DividendAnalytics.StartDateFor(last, "3y"));
        Assert.Null(DividendAnalytics.StartDateFor(last, "all"));

        var points = new List<DividendIndexPoint>();
        for (var year = 2014; year <= 2026; year++)
            points.Add(new DividendIndexPoint(new DateTime(year, 6, 30), 100 + year - 2014));
        var five = DividendAnalytics.Summarize(points, "5y");
        Assert.Equal(new DateTime(2021, 6, 30), five.Bars[0].Date);
        Assert.Equal(6, five.TradingDays);
        var ten = DividendAnalytics.Summarize(points, "10y");
        Assert.Equal(new DateTime(2016, 6, 30), ten.Bars[0].Date);
        Assert.Equal(11, ten.TradingDays);
        var all = DividendAnalytics.Summarize(points, "all");
        Assert.Equal(13, all.TradingDays);
        Assert.Equal(12.0, all.PeriodReturnPct!.Value, 8);
    }

    [Fact]
    public void Dividend_annualized_return_compounds_over_calendar_days_and_skips_short_windows()
    {
        // One calendar year at +21%: annualised ≈ the period return.
        var oneYear = DividendAnalytics.AnnualizedReturnPct(new DateTime(2025, 12, 18), 100, new DateTime(2026, 12, 18), 121);
        Assert.NotNull(oneYear);
        Assert.Equal(21.0, oneYear!.Value, 1);

        // Doubling over 365 days: 2^(365.25/365) − 1 ≈ +100%.
        var doubled = DividendAnalytics.AnnualizedReturnPct(new DateTime(2025, 12, 21), 100, new DateTime(2026, 12, 21), 200);
        Assert.NotNull(doubled);
        Assert.Equal(100.0, doubled!.Value, 0);

        // 100 -> 81 over 731 days: ≈ −10% per year.
        var twoYears = DividendAnalytics.AnnualizedReturnPct(new DateTime(2024, 12, 20), 100, new DateTime(2026, 12, 21), 81);
        Assert.NotNull(twoYears);
        Assert.Equal(-10.0, twoYears!.Value, 1);

        // Intraday / sub-month windows are not annualised; invalid closes return null.
        Assert.Equal(25, DividendAnalytics.MinAnnualizeDays);
        Assert.Null(DividendAnalytics.AnnualizedReturnPct(new DateTime(2026, 12, 18), 100, new DateTime(2026, 12, 21), 105));
        Assert.Null(DividendAnalytics.AnnualizedReturnPct(new DateTime(2025, 12, 18), 0, new DateTime(2026, 12, 18), 105));

        // The 1y visible window (2025-12-19 → 2026-12-18, 110 → 121) annualises to ≈ +10.0%.
        var points = new List<DividendIndexPoint>
        {
            new(new DateTime(2024, 12, 20), 100),
            new(new DateTime(2025, 12, 19), 110),
            new(new DateTime(2026, 12, 18), 121),
        };
        var one = DividendAnalytics.Summarize(points, "1y");
        var cagr = DividendAnalytics.AnnualizedReturnPct(one.Bars[0].Date, one.Bars[0].Close, one.Bars[^1].Date, one.Bars[^1].Close);
        Assert.NotNull(cagr);
        Assert.Equal(10.0, cagr!.Value, 1);
    }

    [Fact]
    public async Task Csindex_pe_history_parser_skips_invalid_rows_and_uses_official_endpoint()
    {
        const string json = """
            {"code":"200","data":[
              {"tradeDate":"20261218","peg":8.32},
              {"tradeDate":"20261217","peg":0},
              {"tradeDate":"20261216","peg":null},
              {"tradeDate":"20261215","peg":8.10},
              {"tradeDate":"bad","peg":8.0}
            ]}
            """;
        using (var doc = JsonDocument.Parse(json))
        {
            var parsed = CsIndexClient.ParseIndexPeHistory(doc.RootElement);
            Assert.Equal(2, parsed.Count);
            Assert.Equal(new DateTime(2026, 12, 15), parsed[0].Date);
            Assert.Equal(8.10, parsed[0].Pe, 8);
            Assert.Equal(8.32, parsed[1].Pe, 8);
        }

        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"code":"200","data":[{"tradeDate":"20261218","peg":9.03}]}""", Encoding.UTF8, "application/json"),
        });
        using var http = new HttpClient(handler);
        var client = new CsIndexClient(http);
        var points = await client.GetIndexPeHistoryAsync("931446");
        Assert.Single(points);
        Assert.NotNull(handler.LastUri);
        Assert.Contains("indexCsiDsPe", handler.LastUri!.AbsoluteUri);
        Assert.Contains("indexCode=931446", handler.LastUri.Query);
    }

    [Fact]
    public void FundDb_valuation_parser_reads_pb_dividend_yield_and_percentiles()
    {
        const string json = """
            {"header":{"code":"h30269.CSI","level":"高"},"metric":"pe","na":false,
             "table":[
               {"name":"市盈率","avg":7.56,"latest":8.98,"percent":78.57,"has_percent":true},
               {"name":"市净率","avg":0.92,"latest":0.86,"percent":62.01,"has_percent":true},
               {"name":"股息率","avg":4.82,"latest":4.62,"percent":43.8,"has_percent":true},
               {"name":"风险溢价(差值)","avg":11.47,"latest":9.628,"percent":22.2,"has_percent":true},
               {"name":"收盘价","avg":9335.8,"latest":11279.17,"percent":null,"has_percent":false}
             ],
             "update_time":"2026-12-18"}
            """;
        using (var doc = JsonDocument.Parse(json))
        {
            var v = FundDbValuationClient.ParseValuation(doc.RootElement);
            Assert.True(v.HasAny);
            Assert.Equal(8.98, v.Pe!.Value, 8);
            Assert.Equal(0.86, v.Pb!.Value, 8);
            Assert.Equal(62.01, v.PbPercentile!.Value, 8);
            Assert.Equal(0.92, v.PbAverage!.Value, 8);
            Assert.Equal(4.62, v.DividendYieldPct!.Value, 8);
            Assert.Equal(43.8, v.DividendYieldPercentile!.Value, 8);
            Assert.Equal(4.82, v.DividendYieldAverage!.Value, 8);
            Assert.Equal(new DateTime(2026, 12, 18), v.UpdateDate);
        }

        // Uncovered indices answer with empty / zero rows: nothing is usable.
        const string empty = """
            {"header":{"code":"HSSCSOY.HI","value":0},"na":false,
             "table":[{"name":"市盈率","avg":null,"latest":0,"percent":0,"has_percent":true},
                      {"name":"市净率","avg":null,"latest":null,"percent":null,"has_percent":false},
                      {"name":"股息率","avg":null,"latest":null,"percent":null,"has_percent":false}],
             "update_time":"2026-12-18"}
            """;
        using (var doc = JsonDocument.Parse(empty))
        {
            var v = FundDbValuationClient.ParseValuation(doc.RootElement);
            Assert.False(v.HasAny);
            Assert.Null(v.Pe);
            Assert.Null(v.Pb);
            Assert.Null(v.DividendYieldPct);
        }
    }

    private static (DividendValuationRaw Raw, List<DividendIndexPoint> Prices, List<GovernmentYieldPoint> Yields) SampleValuationInputs()
    {
        // PE history inside the 10-year window: 10, 12, 8, 10, 11, 14, 11.2 (latest).
        var dates = new[]
        {
            new DateTime(2017, 1, 2), new DateTime(2019, 1, 2), new DateTime(2021, 1, 2),
            new DateTime(2023, 1, 2), new DateTime(2026, 1, 2), new DateTime(2026, 6, 1), new DateTime(2026, 12, 18),
        };
        var peSeries = new List<DividendMetricPoint>
        {
            new(new DateTime(2017, 1, 2), 10.0),
            new(new DateTime(2019, 1, 2), 12.0),
            new(new DateTime(2021, 1, 2), 8.0),
            new(new DateTime(2023, 1, 2), 10.0),
            new(new DateTime(2026, 1, 2), 11.0),
            new(new DateTime(2026, 6, 1), 14.0),
            new(new DateTime(2026, 12, 18), 11.2),
        };
        // An observation older than 10 years must be ignored by the percentile window.
        peSeries.Insert(0, new DividendMetricPoint(new DateTime(2010, 1, 4), 4.0));
        // PB: 4 of 7 window values (0.7, 0.8, 0.85, 0.86) are <= 0.86 -> 57.14%, median 0.86.
        var pbSeries = dates.Select((d, i) => new DividendMetricPoint(d, new[] { 0.9, 1.0, 0.7, 0.8, 0.85, 0.95, 0.86 }[i]))
            .Prepend(new DividendMetricPoint(new DateTime(2010, 1, 4), 1.5))
            .ToList();
        // Dividend yield (%): 4 of 7 window values (4.5, 4.6, 4.2, 4.62) are <= 4.62 -> 57.14%, median 4.62.
        var dySeries = dates.Select((d, i) => new DividendMetricPoint(d, new[] { 5.0, 4.5, 5.5, 4.8, 4.6, 4.2, 4.62 }[i]))
            .ToList();
        var raw = new DividendValuationRaw
        {
            IndexId = "h30269",
            PeSeries = peSeries,
            PbSeries = pbSeries,
            DividendYieldSeries = dySeries,
            ValuationDate = new DateTime(2026, 12, 18),
            Source = "test",
        };
        // 29 closes at 100 and a last close at 110: MA over all 30 = 3010/30 = 100.3333.
        var prices = Enumerable.Range(0, 29)
            .Select(i => new DividendIndexPoint(new DateTime(2026, 1, 2).AddDays(i * 7), 100.0))
            .Append(new DividendIndexPoint(new DateTime(2026, 12, 18), 110.0))
            .ToList();
        var yields = new List<GovernmentYieldPoint>
        {
            new(new DateTime(2006, 3, 1), 2.0),
            new(new DateTime(2026, 12, 18), 1.5),
        };
        return (raw, prices, yields);
    }

    [Fact]
    public void Dividend_valuation_metrics_compute_percentile_spread_deviation_and_temperature()
    {
        var info = DividendIndexCatalog.Get("h30269");
        var (raw, prices, yields) = SampleValuationInputs();
        var m = DividendValuationAnalytics.Evaluate(info, raw, prices, yields);

        // PE: 5 of 7 window values (10, 8, 10, 11, 11.2) are <= 11.2; 2010 observation is outside the window.
        Assert.Equal(11.2, m.PeStats.Value!.Value, 8);
        Assert.Equal(new DateTime(2026, 12, 18), m.PeStats.Date);
        Assert.Equal(new DateTime(2017, 1, 2), m.PeStats.StartDate);
        Assert.Equal(7, m.PeStats.SampleCount);
        Assert.Equal(5.0 / 7.0 * 100, m.PeStats.Percentile!.Value, 8);
        Assert.Equal(11.0, m.PeStats.Median!.Value, 8);
        Assert.Equal(8, m.PeStats.Series.Count); // full history incl. the 2010 point for the curve

        // PB / dividend yield are computed from their own series with the same 10-year window.
        Assert.Equal(0.86, m.PbStats.Value!.Value, 8);
        Assert.Equal(4.0 / 7.0 * 100, m.PbStats.Percentile!.Value, 8);
        Assert.Equal(0.86, m.PbStats.Median!.Value, 8);
        Assert.Equal(4.62, m.DividendYieldStats.Value!.Value, 8);
        Assert.Equal(4.0 / 7.0 * 100, m.DividendYieldStats.Percentile!.Value, 8);
        Assert.Equal(4.62, m.DividendYieldStats.Median!.Value, 8);

        // Equity-bond spread = 100 / 11.2 - 1.5 (10Y yield on 2026-12-18); 4 of 7 spreads are <= it.
        Assert.Equal(1.5, m.TenYearYieldPct!.Value, 8);
        Assert.Equal(100.0 / 11.2 - 1.5, m.SpreadStats.Value!.Value, 8);
        Assert.Equal(4.0 / 7.0 * 100, m.SpreadStats.Percentile!.Value, 8);
        Assert.Equal(new DateTime(2026, 12, 18), m.ValuationDate);

        // 250-day line deviation: 30 closes are fewer than 250, so the average spans all 30 = 3010/30.
        var expectedDev = (110.0 / (3010.0 / 30.0) - 1) * 100;
        Assert.Equal(expectedDev, m.MaDeviationStats.Value!.Value, 8);
        Assert.Equal(3010.0 / 30.0, m.Ma250!.Value, 8);
        Assert.Null(m.MaDeviationStats.Percentile);       // only one deviation observation
        Assert.Equal(1, m.MaDeviationStats.SampleCount);
        Assert.Equal(30, m.PriceSampleDays);

        // Every indicator is available: full weight and exact scores.
        Assert.Equal(100.0, m.AvailableWeight, 8);
        Assert.NotNull(m.Temperature);
        Assert.Equal(1.0, m.Components.Sum(c => c.NormalizedWeight), 8);
        Assert.Equal(m.Temperature!.Value, m.Components.Sum(c => c.Contribution!.Value), 8);
        Assert.Equal(6, m.Components.Count);
        Assert.DoesNotContain(m.Components, c => c.Key == "roe");   // ROE removed in v1.24.0
        DividendTemperatureComponent Comp(string key) => m.Components.First(c => c.Key == key);
        Assert.Equal(5.0 / 7.0 * 100, Comp("valuation_position").Score!.Value, 8);
        Assert.Equal(100 - 4.0 / 7.0 * 100, Comp("dividend_yield").Score!.Value, 8);
        Assert.Equal(100 - 4.0 / 7.0 * 100, Comp("spread").Score!.Value, 8);
        Assert.Equal(DividendValuationAnalytics.LinearScore(expectedDev, 20), Comp("ma_deviation").Score!.Value, 8);
        var peDev = (11.2 / 11.0 - 1) * 100;
        Assert.Equal(DividendValuationAnalytics.LinearScore(peDev, 30), Comp("pe").Score!.Value, 8);
        Assert.Equal(4.0 / 7.0 * 100, Comp("pb").Score!.Value, 8);
        // v1.24.0 base weights: dividend yield 25, PE 25, spread 20, PB 20, valuation position 5, MA deviation 5.
        Assert.Equal(0.25, Comp("dividend_yield").NormalizedWeight, 8);
        Assert.Equal(0.25, Comp("pe").NormalizedWeight, 8);
        Assert.Equal(0.20, Comp("spread").NormalizedWeight, 8);
        Assert.Equal(0.20, Comp("pb").NormalizedWeight, 8);
        Assert.Equal(0.05, Comp("valuation_position").NormalizedWeight, 8);
        Assert.Equal(0.05, Comp("ma_deviation").NormalizedWeight, 8);
        Assert.Equal(DividendValuationAnalytics.ZoneKeyFor(m.Temperature), m.ZoneKey);
    }

    [Fact]
    public void Dividend_temperature_renormalises_partial_data_and_excludes_insufficient_indexes()
    {
        var (raw, prices, yields) = SampleValuationInputs();

        // Partial: PE series + prices + yields, but no PB / dividend yield.
        var partialRaw = raw with { PbSeries = [], DividendYieldSeries = [] };
        var partial = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("931446"), partialRaw, prices, yields);
        Assert.Equal(55.0, partial.AvailableWeight, 8);          // 5 + 20 + 5 + 25 (dividend yield 25 and PB 20 missing)
        Assert.NotNull(partial.Temperature);
        Assert.Equal(1.0, partial.Components.Sum(c => c.NormalizedWeight), 8);
        Assert.Equal(5.0 / 55.0, partial.Components.First(c => c.Key == "valuation_position").NormalizedWeight, 8);
        Assert.Equal(5.0 / 55.0, partial.Components.First(c => c.Key == "ma_deviation").NormalizedWeight, 8);
        Assert.Equal(25.0 / 55.0, partial.Components.First(c => c.Key == "pe").NormalizedWeight, 8);
        Assert.False(partial.Components.First(c => c.Key == "pb").Available);
        Assert.False(partial.Components.First(c => c.Key == "dividend_yield").Available);
        Assert.Null(partial.Components.First(c => c.Key == "dividend_yield").Contribution);
        Assert.Equal(partial.Temperature!.Value, partial.Components.Where(c => c.Contribution is not null).Sum(c => c.Contribution!.Value), 8);

        // Insufficient: prices only -> 5 weight points (MA deviation only), no temperature.
        var thin = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("spcllhcp"), null, prices, yields);
        Assert.Equal(5.0, thin.AvailableWeight, 8);
        Assert.Null(thin.Temperature);
        Assert.Equal(DividendValuationAnalytics.ZoneUnavailable, thin.ZoneKey);
        Assert.Equal("数据不足", thin.ZoneLabel);
        Assert.All(thin.Components, c => Assert.Null(c.Contribution));

        // A complete index has all six indicators (ROE no longer exists in v1.24.0), so its weight is the full 100.
        var full = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("h30269"), raw, prices, yields);
        Assert.Equal(100.0, full.AvailableWeight, 8);
        Assert.Equal(6, full.Components.Count);
        Assert.All(full.Components, c => Assert.True(c.Available));
        Assert.Equal(1.0, full.Components.Sum(c => c.NormalizedWeight), 8);

        // Composite: full (weight 100) + partial (weight 55) count; the thin index is excluded.
        var summary = DividendValuationAnalytics.Summarize([full, partial, thin]);
        Assert.Equal(2, summary.IncludedCount);
        Assert.Equal(3, summary.TotalCount);
        Assert.Equal((full.Temperature!.Value * 100 + partial.Temperature!.Value * 55) / 155.0, summary.Score!.Value, 8);
        // Contributions of the composite components add up to the composite temperature.
        Assert.Equal(summary.Score!.Value, summary.Components.Where(c => c.Contribution is not null).Sum(c => c.Contribution!.Value), 8);
        // Dividend yield exists only on the full index (composite share 100/155): effective weight 25 * 100 / 155.
        Assert.Equal(25.0 * 100.0 / 155.0, summary.Components.First(c => c.Key == "dividend_yield").EffectiveWeight, 8);
        // MA deviation exists on both indices: effective weight (5 + 5) * 100 / 155.
        Assert.Equal(10.0 * 100.0 / 155.0, summary.Components.First(c => c.Key == "ma_deviation").EffectiveWeight, 8);
        // PB exists only on the full index (composite share 100/155): effective weight 20 * 100 / 155.
        Assert.Equal(20.0 * 100.0 / 155.0, summary.Components.First(c => c.Key == "pb").EffectiveWeight, 8);
        Assert.Equal(4.0 / 7.0 * 100, summary.Components.First(c => c.Key == "pb").Score!.Value, 8);
        Assert.Equal("h30269", summary.Indexes[0].IndexId);
        Assert.Null(summary.Indexes[2].Temperature);
        Assert.Equal(DividendValuationAnalytics.ZoneLabelFor(summary.ZoneKey), summary.ZoneLabel);
    }

    [Fact]
    public void Dividend_temperature_history_is_rebuilt_from_data_available_on_each_day()
    {
        var info = DividendIndexCatalog.Get("h30269");
        var (raw, prices, yields) = SampleValuationInputs();
        var m = DividendValuationAnalytics.Evaluate(info, raw, prices, yields);
        var history = m.TemperatureHistory;

        Assert.NotEmpty(history);
        // Timeline = the valuation-series dates (ROE no longer adds quarterly dates in v1.24.0).
        Assert.Equal(new[]
        {
            new DateTime(2017, 1, 2), new DateTime(2019, 1, 2), new DateTime(2021, 1, 2),
            new DateTime(2023, 1, 2), new DateTime(2026, 1, 2), new DateTime(2026, 6, 1), new DateTime(2026, 12, 18),
        }, history.Select(p => p.Date).ToArray());
        Assert.True(history.Zip(history.Skip(1), (a, b) => b.Date > a.Date).All(x => x));
        Assert.All(history, p => Assert.InRange(p.Value, 0, 100));
        // The last history point is the current temperature and uses every indicator.
        Assert.Equal(m.Temperature!.Value, history[^1].Value, 6);
        Assert.Equal(m.ValuationDate, history[^1].Date);
        // 2010 has only a single PE / PB observation -> available weight far below 40 -> no point.
        Assert.DoesNotContain(history, p => p.Date == new DateTime(2010, 1, 4));

        // 2019-01-02: only PE / PB / dividend yield / spread exist (no MA deviation yet);
        // each window contains just the observations up to that day.
        var point = history.Single(p => p.Date == new DateTime(2019, 1, 2));
        var expected =
            (5.0 * 100.0                            // PE percentile 3/3
             + 25.0 * 50.0                           // dividend yield heat = 100 - 1/2*100
             + 20.0 * (100.0 - 100.0 / 3.0)          // spread heat = 100 - 1/3*100
             + 25.0 * DividendValuationAnalytics.LinearScore((12.0 / 10.0 - 1) * 100, 30)   // PE vs median 10
             + 20.0 * (2.0 / 3.0 * 100))             // PB percentile 2/3
            / 95.0;
        Assert.Equal(expected, point.Value, 6);

        // The history of each index is carried through Summarize for the thermometer cards.
        var summary = DividendValuationAnalytics.Summarize([m]);
        Assert.Equal(history.Count, summary.Indexes[0].History.Count);
        Assert.Equal(m.Temperature!.Value, summary.Indexes[0].History[^1].Value, 8);
    }

    [Fact]
    public void Dividend_indicator_catalog_is_weight_descending_and_stats_carry_window_min_max()
    {
        // Card grid / thermometer component list read heaviest weight first (ties keep model order).
        var catalog = DividendValuationAnalytics.ComponentCatalog;
        Assert.Equal(
            new[] { "dividend_yield", "pe", "spread", "pb", "valuation_position", "ma_deviation" },
            catalog.Select(c => c.Key).ToArray());
        Assert.Equal(new[] { 25.0, 25.0, 20.0, 20.0, 5.0, 5.0 }, catalog.Select(c => c.Weight).ToArray());
        Assert.True(catalog.Zip(catalog.Skip(1), (a, b) => a.Weight >= b.Weight).All(x => x));
        Assert.DoesNotContain(catalog, c => c.Key == "roe");   // ROE removed in v1.24.0

        var (raw, prices, yields) = SampleValuationInputs();
        var m = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("h30269"), raw, prices, yields);
        // PE window values: 10, 12, 8, 10, 11, 14, 11.2 -> min 8 at 2021-01-02, max 14 at 2026-06-01.
        Assert.Equal(8.0, m.PeStats.WindowMin!.Value, 8);
        Assert.Equal(14.0, m.PeStats.WindowMax!.Value, 8);
        Assert.Equal(0.7, m.PbStats.WindowMin!.Value, 8);
        Assert.Equal(1.0, m.PbStats.WindowMax!.Value, 8);
        Assert.Equal(4.2, m.DividendYieldStats.WindowMin!.Value, 8);
        Assert.Equal(5.5, m.DividendYieldStats.WindowMax!.Value, 8);
        Assert.Equal(100.0 / 14.0 - 2.0, m.SpreadStats.WindowMin!.Value, 8);
        Assert.Equal(100.0 / 8.0 - 2.0, m.SpreadStats.WindowMax!.Value, 8);

        // An empty series has no window extremes either.
        var none = DividendIndicatorStats.Empty;
        Assert.Null(none.WindowMin);
        Assert.Null(none.WindowMax);
    }

    [Fact]
    public void Dividend_composite_history_chains_each_index_and_matches_the_summary_score()
    {
        var (raw, prices, yields) = SampleValuationInputs();
        var full = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("h30269"), raw, prices, yields);

        // Second index: PE / PB (no dividend yield) + prices for MA deviation; its PE / PB
        // observations sit on different dates (2018-01-03, 2024-01-03, 2026-12-19), so the date
        // union contains a 2026-12-19 point the full index does not have.
        var raw2 = new DividendValuationRaw
        {
            IndexId = "931446",
            PeSeries =
            [
                new(new DateTime(2018, 1, 3), 9.0),
                new(new DateTime(2024, 1, 3), 11.0),
                new(new DateTime(2026, 12, 19), 10.0),
            ],
            PbSeries =
            [
                new(new DateTime(2024, 1, 3), 0.9),
                new(new DateTime(2026, 12, 19), 0.85),
            ],
            ValuationDate = new DateTime(2026, 12, 19),
            Source = "test",
        };
        var partial = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("931446"), raw2, prices, yields);
        Assert.Equal(75.0, partial.AvailableWeight, 8); // valuation position 5 + spread 20 + MA deviation 5 + PE 25 + PB 20 (dividend yield 25 missing)
        Assert.NotNull(partial.Temperature);

        // Third index: prices only (< 40 weight) has no temperature and must not enter the chain.
        var thin = DividendValuationAnalytics.Evaluate(DividendIndexCatalog.Get("spcllhcp"), null, prices, yields);
        Assert.Null(thin.Temperature);

        var composite = DividendValuationAnalytics.BuildCompositeHistory([full, partial, thin]);
        var sources = new[] { full, partial };
        var dates = sources.SelectMany(s => s.TemperatureHistory.Select(p => p.Date.Date)).Distinct().OrderBy(d => d).ToList();
        var expected = new List<DividendMetricPoint>();
        foreach (var date in dates)
        {
            double weight = 0, weighted = 0;
            foreach (var s in sources)
            {
                var last = s.TemperatureHistory.LastOrDefault(p => p.Date.Date <= date);
                if (last is null) continue;
                weight += s.AvailableWeight;
                weighted += last.Value * s.AvailableWeight;
            }
            expected.Add(new DividendMetricPoint(date, weighted / weight));
        }
        Assert.Equal(expected.Count, composite.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i].Date, composite[i].Date);
            Assert.Equal(expected[i].Value, composite[i].Value, 8);
        }
        Assert.Contains(composite, p => p.Date == new DateTime(2026, 12, 19));
        Assert.True(composite.Count > full.TemperatureHistory.Count);
        Assert.True(composite.Zip(composite.Skip(1), (a, b) => b.Date > a.Date).All(x => x));
        Assert.All(composite, p => Assert.InRange(p.Value, 0, 100));

        // The final point equals the composite temperature reported by Summarize.
        var summary = DividendValuationAnalytics.Summarize([full, partial, thin]);
        Assert.Equal(2, summary.IncludedCount);
        Assert.Equal(summary.Score!.Value, composite[^1].Value, 8);
        Assert.Equal((full.Temperature!.Value * 100 + partial.Temperature!.Value * 75) / 175.0, composite[^1].Value, 8);

        Assert.Empty(DividendValuationAnalytics.BuildCompositeHistory([]));
        Assert.Empty(DividendValuationAnalytics.BuildCompositeHistory([thin]));
    }

    [Fact]
    public void Dividend_temperature_zones_and_linear_scores_are_bounded()
    {
        Assert.Equal("ice", DividendValuationAnalytics.ZoneKeyFor(0));
        Assert.Equal("ice", DividendValuationAnalytics.ZoneKeyFor(19.99));
        Assert.Equal("cold", DividendValuationAnalytics.ZoneKeyFor(20));
        Assert.Equal("neutral", DividendValuationAnalytics.ZoneKeyFor(40));
        Assert.Equal("warm", DividendValuationAnalytics.ZoneKeyFor(60));
        Assert.Equal("hot", DividendValuationAnalytics.ZoneKeyFor(80));
        Assert.Equal("hot", DividendValuationAnalytics.ZoneKeyFor(100));
        Assert.Equal("na", DividendValuationAnalytics.ZoneKeyFor(null));
        Assert.Equal("数据不足", DividendValuationAnalytics.ZoneLabelFor("na"));
        Assert.Equal(50, DividendValuationAnalytics.LinearScore(0, 20), 8);
        Assert.Equal(100, DividendValuationAnalytics.LinearScore(35, 20), 8);
        Assert.Equal(0, DividendValuationAnalytics.LinearScore(-35, 20), 8);
        Assert.Equal(75, DividendValuationAnalytics.LinearScore(10, 20), 8);
        IReadOnlyList<double> four = [1, 2, 3, 4];
        Assert.Equal(25, DividendValuationAnalytics.PercentileOf(four, 1)!.Value, 8);
        Assert.Equal(100, DividendValuationAnalytics.PercentileOf(four, 9)!.Value, 8);
        Assert.Null(DividendValuationAnalytics.PercentileOf([], 5));
        Assert.Equal(2.5, DividendValuationAnalytics.Median(four)!.Value, 8);
        IReadOnlyList<double> three = [3, 1, 2];
        Assert.Equal(2, DividendValuationAnalytics.Median(three)!.Value, 8);
        Assert.Equal("10年", DividendValuationAnalytics.WindowLabel(new DateTime(2016, 12, 21), new DateTime(2026, 12, 21)));
        Assert.Equal("近5.1年", DividendValuationAnalytics.WindowLabel(new DateTime(2021, 11, 19), new DateTime(2026, 12, 21)));
        Assert.Equal("近1.7年", DividendValuationAnalytics.WindowLabel(new DateTime(2025, 4, 9), new DateTime(2026, 12, 21)));
        Assert.Equal("近3个月", DividendValuationAnalytics.WindowLabel(new DateTime(2026, 9, 30), new DateTime(2026, 12, 21)));
        Assert.Equal(100.0, DividendValuationAnalytics.ComponentCatalog.Sum(c => c.Weight), 8);
        Assert.Equal(6, DividendValuationAnalytics.ComponentCatalog.Count);
        Assert.DoesNotContain(DividendValuationAnalytics.ComponentCatalog, c => c.Key == "roe");
        Assert.Equal(5, DividendValuationAnalytics.WeightValuationPosition);
        Assert.Equal(25, DividendValuationAnalytics.WeightDividendYield);
        Assert.Equal(20, DividendValuationAnalytics.WeightSpread);
        Assert.Equal(5, DividendValuationAnalytics.WeightMaDeviation);
        Assert.Equal(25, DividendValuationAnalytics.WeightPe);
        Assert.Equal(20, DividendValuationAnalytics.WeightPb);
    }

    [Fact]
    public void EfIndex_parsers_read_pe_pb_and_dividend_yield_series()
    {
        const string valuationJson = """
            [{"trdDt":"2026-12-18","pETtm":8.97,"pBLf":0.85,"pSTtm":1.2,"pCFTtm":5.1,"pETtm10Y":78.4,"pBLf10Y":60.5},
             {"trdDt":"2026-12-21","pETtm":9.01,"pBLf":0.86,"pSTtm":1.25,"pCFTtm":5.2,"pETtm10Y":79.1,"pBLf10Y":61.2},
             {"trdDt":"2026-12-19","pETtm":0,"pBLf":null,"pSTtm":0,"pCFTtm":null,"pETtm10Y":0,"pBLf10Y":0},
             {"trdDt":"bad-date","pETtm":8.0,"pBLf":0.8}]
            """;
        var (pe, pb) = EfIndexValuationClient.ParseValuationPercentile(valuationJson);
        Assert.Equal(2, pe.Count);
        Assert.Equal(new DateTime(2026, 12, 18), pe[0].Date);
        Assert.Equal(new DateTime(2026, 12, 21), pe[^1].Date);
        Assert.Equal(9.01, pe[^1].Value, 8);
        Assert.Equal(2, pb.Count);
        Assert.Equal(0.86, pb[^1].Value, 8);
        var (pe2, pb2, ps, cf) = EfIndexValuationClient.ParseValuationSeries(valuationJson);
        Assert.Equal(2, pe2.Count);
        Assert.Equal(2, pb2.Count);
        Assert.Equal(2, ps.Count);
        Assert.Equal(1.25, ps[^1].Value, 8);
        Assert.Equal(2, cf.Count);
        Assert.Equal(5.2, cf[^1].Value, 8);

        const string financialJson = """
            [{"trdDt":"2026-09-30","rOE":9.05,"netProfitYoy":6.25},
             {"trdDt":"2026-06-30","rOE":9.66,"netProfitYoy":19.38},
             {"trdDt":"2026-03-31","rOE":null,"netProfitYoy":-3.5},
             {"trdDt":"bad-date","rOE":5,"netProfitYoy":5}]
            """;
        var financial = EfIndexValuationClient.ParseFinancialIndicator(financialJson);
        Assert.Equal(2, financial.RoeSeries.Count);
        Assert.Equal(new DateTime(2026, 6, 30), financial.RoeSeries[0].Date);
        Assert.Equal(new DateTime(2026, 9, 30), financial.RoeSeries[1].Date);
        Assert.Equal(9.05, financial.RoeSeries[^1].Value, 8);
        Assert.Equal(3, financial.NetProfitGrowthSeries.Count);
        Assert.Equal(-3.5, financial.NetProfitGrowthSeries[0].Value, 8);
        Assert.Equal(6.25, financial.NetProfitGrowthSeries[^1].Value, 8);
        Assert.False(EfIndexValuationClient.ParseFinancialIndicator("not json").HasAny);

        const string dividendJson = """
            [{"dividendYield":4.49,"trdCode":"h30269","trdDt":"2026-12-21"},
             {"dividendYield":0,"trdDt":"2026-12-20"},
             {"trdDt":"2026-12-19"}]
            """;
        var dy = EfIndexValuationClient.ParseDividendRatio(dividendJson);
        Assert.Single(dy);
        Assert.Equal(new DateTime(2026, 12, 21), dy[0].Date);
        Assert.Equal(4.49, dy[0].Value, 8);
        Assert.Empty(EfIndexValuationClient.ParseDividendRatio("not json"));
    }

    [Fact]
    public void Xushilu_parser_reads_ascending_history_and_skips_invalid_points()
    {
        const string json = """
            {"data":{"series":[
               {"trade_date":"2026-12-21","value":9.83,"is_weekly":false,"calc_src":"pingan_index"},
               {"trade_date":"2021-11-19","value":5.9,"is_weekly":true,"calc_src":"pingan_index"},
               {"trade_date":"2026-12-20","value":0,"is_weekly":true,"calc_src":"pingan_index"},
               {"trade_date":"2026-12-19","value":null,"is_weekly":true}],
             "stats":{"metric":"pe_ttm","pct":98.15}},"meta":{"rows":4}}
            """;
        var series = XushiluValuationClient.ParseHistory(json);
        Assert.Equal(2, series.Count);
        Assert.Equal(new DateTime(2021, 11, 19), series[0].Date);
        Assert.Equal(5.9, series[0].Value, 8);
        Assert.Equal(new DateTime(2026, 12, 21), series[^1].Date);
        Assert.Equal(9.83, series[^1].Value, 8);
        Assert.Empty(XushiluValuationClient.ParseHistory("""{"data":{"series":[]}}"""));
        Assert.Empty(XushiluValuationClient.ParseHistory("not json"));
    }

    [Fact]
    public void Growth_catalog_lists_four_growth_indices_and_routes_data_sources()
    {
        Assert.Equal(["000510", "399006", "000688", "HSIII"],
            GrowthIndexCatalog.All.Select(x => x.Id).ToArray());
        Assert.Equal(4, GrowthIndexCatalog.All.Select(x => x.Id).Distinct().Count());

        var csiA500 = GrowthIndexCatalog.Get("000510");
        Assert.Equal("中证A500", csiA500.Name);
        Assert.Equal("中证A500指数", csiA500.FullName);
        Assert.Equal(DividendIndexProvider.CsIndex, csiA500.Provider);
        Assert.Equal("000510", csiA500.ProviderSymbol);
        Assert.Equal("SH000510", csiA500.QuoteSymbol);
        Assert.Equal("000510", csiA500.EfIndexCode);

        var chinext = GrowthIndexCatalog.Get("399006");
        Assert.Equal("创业板指", chinext.Name);
        Assert.Equal(DividendIndexProvider.Tencent, chinext.Provider);
        Assert.Equal("sz399006", chinext.ProviderSymbol);
        Assert.Equal("SZ399006", chinext.QuoteSymbol);

        Assert.Equal(DividendIndexProvider.CsIndex, GrowthIndexCatalog.Get("000688").Provider);
        Assert.Equal("SH000688", GrowthIndexCatalog.Get("000688").QuoteSymbol);

        var hsiii = GrowthIndexCatalog.Get("HSIII");
        Assert.Equal("恒生互联网", hsiii.Name);
        Assert.Equal("恒生互联网科技业指数", hsiii.FullName);
        Assert.Equal("HSIII", hsiii.Code);
        Assert.Equal("港股", hsiii.Market);
        Assert.Equal("HKD", hsiii.Currency);
        Assert.Equal(DividendIndexProvider.Xueqiu, hsiii.Provider);
        Assert.Equal("HKHSIII", hsiii.ProviderSymbol);
        Assert.Equal(DividendQuoteProvider.Xueqiu, hsiii.QuoteProvider);
        Assert.Equal("HKHSIII", hsiii.QuoteSymbol);
        Assert.Equal("HSIII", hsiii.EfIndexCode);
        Assert.Equal(new TimeSpan(16, 0, 0), hsiii.CloseTime);

        Assert.Equal(4, GrowthIndexCatalog.All.Count(x => x.QuoteProvider == DividendQuoteProvider.Xueqiu));
        Assert.All(GrowthIndexCatalog.All, x => Assert.False(string.IsNullOrWhiteSpace(x.EfIndexCode)));
        // 中证红利 (000922) is the benchmark of the 成长比值 indicator, fetched via Tencent kline (sh000922).
        Assert.Equal("sh000922", GrowthIndexCatalog.DividendBenchmark.ProviderSymbol);
        Assert.Equal(DividendIndexProvider.Tencent, GrowthIndexCatalog.DividendBenchmark.Provider);
        Assert.Throws<ArgumentException>(() => GrowthIndexCatalog.Get("000300"));
        Assert.Throws<ArgumentException>(() => GrowthIndexCatalog.Get("HSTECH"));
        Assert.Throws<ArgumentException>(() => GrowthIndexCatalog.Get("h30269"));
    }

    [Fact]
    public void Tencent_kline_json_parses_daily_closes_in_range()
    {
        const string json = """
            {"code":0,"msg":"","data":{"sz399006":{"qfqday":[
              ["2026-12-23","2286.33","2227.33","2290.30","2222.10","142916358"],
              ["2026-12-24","2238.53","2236.67","2259.64","2224.06","106427397"],
              ["2026-12-25","2238.00","0","2259.00","2224.00","1"],
              ["bad-date","1","2","3","4","5"]],
              "qt":{}}}}
            """;
        using var doc = JsonDocument.Parse(json);
        var points = DividendIndexClient.ParseTencentKline(doc.RootElement, "sz399006",
            new DateTime(2026, 12, 24), new DateTime(2026, 12, 31));
        var point = Assert.Single(points);
        Assert.Equal(new DateTime(2026, 12, 24), point.Date);
        Assert.Equal(2236.67, point.Close, 8);
        Assert.Empty(DividendIndexClient.ParseTencentKline(doc.RootElement, "sz399673",
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31)));
    }

    [Fact]
    public void Tencent_kline_json_parses_hk_index_day_rows()
    {
        // Some Tencent symbols come back under "day" (no qfqday); both shapes are accepted.
        const string json = """
            {"code":0,"msg":"","data":{"hkHSTECH":{"day":[
              ["2026-12-23","3582.40","3592.58","3664.00","3578.58","1385027532"],
              ["2026-12-24","3579.24","3621.78","3640.10","3560.00","900000000"]],
              "qt":{}}}}
            """;
        using var doc = JsonDocument.Parse(json);
        var points = DividendIndexClient.ParseTencentKline(doc.RootElement, "hkHSTECH",
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2026, 12, 23), points[0].Date);
        Assert.Equal(3592.58, points[0].Close, 8);
        Assert.Equal(new DateTime(2026, 12, 24), points[1].Date);
        Assert.Equal(3621.78, points[1].Close, 8);
    }

    [Fact]
    public void Xueqiu_kline_json_parses_daily_closes_in_range()
    {
        // Sample payload from https://stock.xueqiu.com/v5/stock/chart/kline.json?symbol=HKHSIII&period=day
        // (timestamps are Beijing midnight, close is the 6th value).
        const string json = """
            {"error_code":0,"data":{"symbol":"HKHSIII","column":["timestamp","volume","open","high","low","close","chg","percent","turnoverrate","amount","volume_post","amount_post"],"item":[
              [1798041600000,714380079,1779.21,1807.29,1779.21,1800.02,12.77,0.71,0,21572069642.4,null,null],
              [1797955200000,700000000,1750.00,1790.00,1745.00,1787.25,9.72,0.55,0,1000.0,null,null],
              [1797868800000,600000000,1740.00,1760.00,1735.00,1777.53,0,0,0,1000.0,null,null],
              [1797868800000,1,1,1,1,0,0,0,0,1,null,null],
              [1590000000000,1,1,1,1,999.99,0,0,0,1,null,null],
              ["bad",1,2]]}}
            """;
        using var doc = JsonDocument.Parse(json);
        var points = DividendQuoteClient.ParseXueqiuKline(doc.RootElement,
            new DateTime(2026, 12, 23), new DateTime(2026, 12, 31));
        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2026, 12, 23), points[0].Date);
        Assert.Equal(1787.25, points[0].Close, 8);
        Assert.Equal(new DateTime(2026, 12, 24), points[1].Date);
        Assert.Equal(1800.02, points[1].Close, 8);

        var single = DividendQuoteClient.ParseXueqiuKline(doc.RootElement,
            new DateTime(2026, 12, 24), new DateTime(2026, 12, 24));
        var point = Assert.Single(single);
        Assert.Equal(1800.02, point.Close, 8);

        Assert.Empty(DividendQuoteClient.ParseXueqiuKline(doc.RootElement,
            new DateTime(2030, 1, 1), new DateTime(2030, 12, 31)));
        Assert.Empty(DividendQuoteClient.ParseXueqiuKline(
            JsonDocument.Parse("""{"error_code":400016,"data":null}""").RootElement,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31)));
    }

    [Fact]
    public void Growth_valuation_model_uses_the_ten_indicator_weights_and_catalog_order()
    {
        Assert.Equal(10, GrowthValuationAnalytics.ComponentCatalog.Count);
        Assert.Equal(
            ["historical_level", "growth_ratio", "pb", "pe", "ps", "roe", "erp", "peg", "dividend_yield", "fcf"],
            GrowthValuationAnalytics.ComponentCatalog.Select(c => c.Key).ToArray());
        Assert.Equal(
            [15.0, 15.0, 10.0, 10.0, 10.0, 10.0, 10.0, 10.0, 5.0, 5.0],
            GrowthValuationAnalytics.ComponentCatalog.Select(c => c.Weight).ToArray());
        Assert.Equal(100.0, GrowthValuationAnalytics.ComponentCatalog.Sum(c => c.Weight), 8);
        // Strictly non-increasing weights (ties keep the model order).
        var weights = GrowthValuationAnalytics.ComponentCatalog.Select(c => c.Weight).ToList();
        for (var i = 1; i < weights.Count; i++) Assert.True(weights[i] <= weights[i - 1]);

        Assert.Equal(15, GrowthValuationAnalytics.WeightHistoricalLevel);
        Assert.Equal(15, GrowthValuationAnalytics.WeightGrowthRatio);
        Assert.Equal(10, GrowthValuationAnalytics.WeightPb);
        Assert.Equal(10, GrowthValuationAnalytics.WeightPe);
        Assert.Equal(10, GrowthValuationAnalytics.WeightPs);
        Assert.Equal(10, GrowthValuationAnalytics.WeightRoe);
        Assert.Equal(10, GrowthValuationAnalytics.WeightErp);
        Assert.Equal(10, GrowthValuationAnalytics.WeightPeg);
        Assert.Equal(5, GrowthValuationAnalytics.WeightDividendYield);
        Assert.Equal(5, GrowthValuationAnalytics.WeightFcf);
    }

    [Fact]
    public void Growth_valuation_metrics_compute_all_ten_indicators_and_temperature()
    {
        var info = GrowthIndexCatalog.Get("399006");
        var (raw, prices, yields, benchmark) = SampleGrowthInputs();
        var m = GrowthValuationAnalytics.Evaluate(info, raw, prices, yields, benchmark);

        // Independent indicator values and 10-year window percentiles.
        Assert.Equal(20.0, m.PeStats.Value!.Value, 8);
        Assert.Equal(100.0, m.PeStats.Percentile!.Value, 8);
        Assert.Equal(3.0, m.PbStats.Value!.Value, 8);
        Assert.Equal(5.0, m.PsStats.Value!.Value, 8);
        Assert.Equal(100.0, m.PsStats.Percentile!.Value, 8);
        Assert.Equal(2.5, m.DividendYieldStats.Value!.Value, 8);
        Assert.Equal(20.0, m.DividendYieldStats.Percentile!.Value, 8);
        // FCF yield proxy = 100 / P/CF = 100 / 10 = 10%.
        Assert.Equal(10.0, m.FcfStats.Value!.Value, 8);
        Assert.Equal(20.0, m.FcfStats.Percentile!.Value, 8);
        // ERP = 100 / 20 - 1.5 = 3.5%.
        Assert.Equal(3.5, m.ErpStats.Value!.Value, 8);
        Assert.Equal(20.0, m.ErpStats.Percentile!.Value, 8);
        Assert.Equal(16.0, m.RoeStats.Value!.Value, 8);
        Assert.Equal(100.0, m.RoeStats.Percentile!.Value, 8);
        // PEG = PE / net-profit YoY growth = 20 / 20 = 1.0.
        Assert.Equal(1.0, m.PegStats.Value!.Value, 8);
        Assert.Equal(100.0, m.PegStats.Percentile!.Value, 8);
        Assert.Equal(140.0, m.HistoricalLevelStats.Value!.Value, 8);
        Assert.Equal(100.0, m.HistoricalLevelStats.Percentile!.Value, 8);
        // 成长比值 = 中证红利 120 / index 140.
        Assert.Equal(120.0 / 140.0, m.GrowthRatioStats.Value!.Value, 8);
        Assert.Equal(20.0, m.GrowthRatioStats.Percentile!.Value, 8);
        Assert.Equal(new DateTime(2026, 12, 18), m.ValuationDate);

        // Every indicator available: full weight, 10 components, exact heat scores.
        Assert.Equal(100.0, m.AvailableWeight, 8);
        Assert.NotNull(m.Temperature);
        Assert.Equal(10, m.Components.Count);
        Assert.Equal(1.0, m.Components.Sum(c => c.NormalizedWeight), 8);
        Assert.Equal(m.Temperature!.Value, m.Components.Sum(c => c.Contribution!.Value), 8);
        DividendTemperatureComponent Comp(string key) => m.Components.First(c => c.Key == key);
        Assert.Equal(100.0, Comp("historical_level").Score!.Value, 8);
        Assert.Equal(80.0, Comp("growth_ratio").Score!.Value, 8);      // 100 - 20
        Assert.Equal(100.0, Comp("pb").Score!.Value, 8);
        Assert.Equal(100.0, Comp("pe").Score!.Value, 8);
        Assert.Equal(100.0, Comp("ps").Score!.Value, 8);
        Assert.Equal(0.0, Comp("roe").Score!.Value, 8);                // 100 - 100
        Assert.Equal(80.0, Comp("erp").Score!.Value, 8);
        Assert.Equal(100.0, Comp("peg").Score!.Value, 8);
        Assert.Equal(80.0, Comp("dividend_yield").Score!.Value, 8);
        Assert.Equal(80.0, Comp("fcf").Score!.Value, 8);
        Assert.Equal(0.15, Comp("historical_level").NormalizedWeight, 8);
        Assert.Equal(0.15, Comp("growth_ratio").NormalizedWeight, 8);
        Assert.Equal(0.10, Comp("pb").NormalizedWeight, 8);
        Assert.Equal(0.10, Comp("peg").NormalizedWeight, 8);
        Assert.Equal(0.05, Comp("dividend_yield").NormalizedWeight, 8);
        Assert.Equal(0.05, Comp("fcf").NormalizedWeight, 8);
        // Weighted heat: (15*100 + 15*80 + 10*100*4 + 10*0 + 10*80 + 10*100 + 5*80 + 5*80) / 100 = 83.0.
        Assert.Equal(83.0, m.Temperature.Value, 8);
        Assert.Equal(GrowthValuationAnalytics.ZoneKeyFor(m.Temperature), m.ZoneKey);
        // The daily temperature history ends at the current temperature.
        Assert.True(m.TemperatureHistory.Count > 1);
        Assert.Equal(m.Temperature.Value, m.TemperatureHistory[^1].Value, 8);
        Assert.Equal(new DateTime(2026, 12, 18), m.TemperatureHistory[^1].Date);
    }

    [Fact]
    public void Growth_temperature_renormalises_missing_indicators_and_requires_weight_threshold()
    {
        var info = GrowthIndexCatalog.Get("HSIII");
        var (raw, prices, yields, benchmark) = SampleGrowthInputs();

        // 恒生互联网 has no financial-indicator file: ROE (10) and PEG (10) drop out.
        var partialRaw = raw with { RoeSeries = [], NetProfitGrowthSeries = [] };
        var partial = GrowthValuationAnalytics.Evaluate(info, partialRaw, prices, yields, benchmark);
        Assert.Equal(80.0, partial.AvailableWeight, 8);
        Assert.NotNull(partial.Temperature);
        Assert.Equal(91.25, partial.Temperature!.Value, 8);           // (8300 - 0*10 - 100*10) / 80
        Assert.Equal(1.0, partial.Components.Sum(c => c.NormalizedWeight), 8);
        Assert.False(partial.Components.First(c => c.Key == "roe").Available);
        Assert.False(partial.Components.First(c => c.Key == "peg").Available);
        Assert.Null(partial.Components.First(c => c.Key == "roe").Contribution);
        Assert.Equal(15.0 / 80.0, partial.Components.First(c => c.Key == "historical_level").NormalizedWeight, 8);
        Assert.Equal(10.0 / 80.0, partial.Components.First(c => c.Key == "erp").NormalizedWeight, 8);

        // Prices + benchmark only: 历史点位 15 + 成长比值 15 = 30 < 40 -> no temperature.
        var thin = GrowthValuationAnalytics.Evaluate(info, null, prices, yields, benchmark);
        Assert.Equal(30.0, thin.AvailableWeight, 8);
        Assert.Null(thin.Temperature);
        Assert.Equal(GrowthValuationAnalytics.ZoneUnavailable, thin.ZoneKey);
        Assert.Equal("数据不足", thin.ZoneLabel);
        Assert.All(thin.Components, c => Assert.Null(c.Contribution));

        // Prices without the 中证红利 benchmark: only 历史点位 (15) remains.
        var noBenchmark = GrowthValuationAnalytics.Evaluate(info, null, prices, yields);
        Assert.Equal(15.0, noBenchmark.AvailableWeight, 8);
        Assert.Null(noBenchmark.Temperature);
        Assert.False(noBenchmark.Components.First(c => c.Key == "growth_ratio").Available);
    }

    [Fact]
    public void Growth_composite_temperature_weights_each_index_by_available_weight()
    {
        var info = GrowthIndexCatalog.Get("399006");
        var (raw, prices, yields, benchmark) = SampleGrowthInputs();
        var full = GrowthValuationAnalytics.Evaluate(info, raw, prices, yields, benchmark);
        var partial = GrowthValuationAnalytics.Evaluate(info, raw with { RoeSeries = [], NetProfitGrowthSeries = [] },
            prices, yields, benchmark);
        var thin = GrowthValuationAnalytics.Evaluate(info, null, prices, yields, benchmark);

        var summary = GrowthValuationAnalytics.Summarize([full, partial, thin]);
        Assert.Equal(2, summary.IncludedCount);
        Assert.Equal(3, summary.TotalCount);
        Assert.Null(summary.Indexes[2].Temperature);
        Assert.Equal((full.Temperature!.Value * 100 + partial.Temperature!.Value * 80) / 180.0, summary.Score!.Value, 8);
        Assert.Equal(summary.Score.Value,
            summary.Components.Where(c => c.Contribution is not null).Sum(c => c.Contribution!.Value), 8);
        // 历史点位 weight 15 is available on both included indexes: effective composite weight = 30 / 180.
        Assert.Equal(30.0 * 100.0 / 180.0, summary.Components.First(c => c.Key == "historical_level").EffectiveWeight, 8);
        // ROE only exists on the full index (share 100 / 180).
        Assert.Equal(10.0 * 100.0 / 180.0, summary.Components.First(c => c.Key == "roe").EffectiveWeight, 8);
        Assert.Equal(0.0, summary.Components.First(c => c.Key == "roe").Score!.Value, 8);
    }

    private static (DividendValuationRaw Raw, List<DividendIndexPoint> Prices,
        List<GovernmentYieldPoint> Yields, List<DividendIndexPoint> Benchmark) SampleGrowthInputs()
    {
        var d0 = new DateTime(2024, 1, 2);
        var d1 = new DateTime(2025, 1, 2);
        var d2 = new DateTime(2026, 1, 2);
        var d3 = new DateTime(2026, 6, 1);
        var d4 = new DateTime(2026, 12, 18);
        var raw = new DividendValuationRaw
        {
            IndexId = "399006",
            PeSeries = [new(d0, 10), new(d1, 12), new(d2, 14), new(d3, 16), new(d4, 20)],
            PbSeries = [new(d0, 1.0), new(d1, 1.5), new(d2, 2.0), new(d3, 2.5), new(d4, 3.0)],
            PsSeries = [new(d0, 1.0), new(d1, 2.0), new(d2, 3.0), new(d3, 4.0), new(d4, 5.0)],
            DividendYieldSeries = [new(d0, 5.0), new(d1, 4.0), new(d2, 3.5), new(d3, 3.0), new(d4, 2.5)],
            CashFlowSeries = [new(d0, 5), new(d1, 6), new(d2, 7), new(d3, 8), new(d4, 10)],
            RoeSeries =
            [
                new(new DateTime(2024, 3, 31), 10),
                new(new DateTime(2024, 9, 30), 12),
                new(new DateTime(2025, 9, 30), 14),
                new(new DateTime(2026, 9, 30), 16),
            ],
            NetProfitGrowthSeries = [new(new DateTime(2024, 3, 31), 20)],
            ValuationDate = d4,
            Source = "test",
        };
        var prices = new List<DividendIndexPoint>
        {
            new(d0, 100), new(d1, 110), new(d2, 120), new(d3, 130), new(d4, 140),
        };
        var benchmark = new List<DividendIndexPoint>
        {
            new(d0, 100), new(d1, 105), new(d2, 110), new(d3, 115), new(d4, 120),
        };
        var yields = new List<GovernmentYieldPoint>
        {
            new(d0, 2.0), new(d1, 2.0), new(d2, 1.8), new(d3, 1.7), new(d4, 1.5),
        };
        return (raw, prices, yields, benchmark);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

        public int Requests { get; private set; }
        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            LastUri = request.RequestUri;
            return Task.FromResult(_responder(request));
        }
    }
}
