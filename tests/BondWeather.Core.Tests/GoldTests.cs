using System.IO.Compression;
using System.Text;
using BondWeather.Core.Analytics;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.Core.Tests;

public class GoldTests
{
    [Fact]
    public void Gold_parsers_read_kline_trends_and_treasury_series()
    {
        var kline = GoldDataClient.ParseEastmoneyKlines(
            """{"rc":0,"data":{"code":"XAU","klines":["2026-12-22,3600.0,3610.5,3620.0,3590.0,0,0,0,0,0,0","2026-12-23,3610.5,3620.8,3625.0,3605.0,0,0,0,0,0,0"]}}""");
        Assert.Equal(2, kline.Count);
        Assert.Equal(new DateTime(2026, 12, 22), kline[0].Date);
        Assert.Equal(3610.5, kline[0].Close, 6);
        Assert.Equal(3620.8, kline[1].Close, 6);
        Assert.Empty(GoldDataClient.ParseEastmoneyKlines("""{"rc":0,"data":null}"""));

        var (trends, preClose) = GoldDataClient.ParseEastmoneyTrends(
            """{"data":{"preClose":3599.6,"trends":["2026-12-23 09:00,3600.0,3601.5,3602.0,3599.0,0,0,0","2026-12-23 09:01,3601.5,3603.2,3604.0,3600.0,0,0,0"]}}""");
        Assert.Equal(3599.6, preClose, 6);
        Assert.Equal(2, trends.Count);
        Assert.Equal(new DateTime(2026, 12, 23, 9, 1, 0), trends[1].Time);
        Assert.Equal(3603.2, trends[1].Price, 6);

        var shanghai = GoldDataClient.ParseEastmoneyKlines(
            """{"rc":0,"data":{"code":"aum","name":"沪金主连","klines":["2026-12-22,780.0,782.5,784.0,778.0,0,0,0,0,0,0"]}}""");
        Assert.Single(shanghai);
        Assert.Equal(782.5, shanghai[0].Close, 6);

        var copper = GoldDataClient.ParseEastmoneyKlines(
            """{"rc":0,"data":{"code":"HG00Y","klines":["2026-12-22,5.40,5.48,5.50,5.38,0,0,0,0,0,0"]}}""");
        Assert.Single(copper);
        Assert.Equal(5.48, copper[0].Close, 6);

        var treasury = GoldDataClient.ParseTreasuryRealYieldCsv(
            "Date,\"5 YR\",\"7 YR\",\"10 YR\",\"20 YR\"\n12/22/2026,2.70,2.77,2.86,3.11\n12/21/2026,2.73,2.79,2.87,3.11\n12/18/2026,2.69,2.76,,\n");
        Assert.Equal(2, treasury.Count);
        Assert.Equal(new DateTime(2026, 12, 21), treasury[0].Date);
        Assert.Equal(2.87, treasury[0].Value, 6);
        Assert.Equal(2.86, treasury[1].Value, 6);
    }

    [Fact]
    public void Sina_parsers_read_daily_and_minute_series()
    {
        const string globalDaily = """
        /*<script>location.href='//sina.com';</script>*/
        var t=([{"date":"2026-12-21","open":"3610.0","high":"3620.0","low":"3600.0","close":"3618.68","volume":"0"},{"date":"2026-12-22","open":"3620.0","high":"3629.0","low":"3567.0","close":"3599.32","volume":"0"}]);
        """;
        var global = GoldDataClient.ParseSinaDaily(globalDaily);
        Assert.Equal(2, global.Count);
        Assert.Equal(new DateTime(2026, 12, 22), global[1].Date);
        Assert.Equal(3599.32, global[1].Close, 6);

        const string innerDaily = """
        var t=([{"d":"2026-12-21","o":"791.10","h":"798.80","l":"785.62","c":"790.66","v":"248888"},{"d":"2026-12-22","o":"786.84","h":"795.90","l":"777.80","c":"778.32","v":"263043"}]);
        """;
        var inner = GoldDataClient.ParseSinaDaily(innerDaily);
        Assert.Equal(2, inner.Count);
        Assert.Equal(new DateTime(2026, 12, 22), inner[1].Date);
        Assert.Equal(778.32, inner[1].Close, 6);
        Assert.Empty(GoldDataClient.ParseSinaDaily("var t=(null);"));

        const string globalMin = """
        var t=({"minLine_1d":[["2026-12-23","3599.320","LIFFE","","07:00","3604.230","0","0","3604.727","2026-12-23 07:00:00"],["07:01","3601.750","0","0","3603.928","2026-12-23 07:01:00"],["14:06","3590.750","0","0","3596.999","2026-12-23 14:06:00"]]});
        """;
        var (spotPoints, spotPreClose) = GoldDataClient.ParseSinaGlobalMinLine(globalMin);
        Assert.Equal(3599.32, spotPreClose, 6);
        Assert.Equal(3, spotPoints.Count);
        Assert.Equal(new DateTime(2026, 12, 23, 7, 0, 0), spotPoints[0].Time);
        Assert.Equal(3604.23, spotPoints[0].Price, 6);
        Assert.Equal(new DateTime(2026, 12, 23, 14, 6, 0), spotPoints[2].Time);
        Assert.Equal(3590.75, spotPoints[2].Price, 6);

        const string innerMin = """
        var t=([["21:00","773.860","773.558","3340","169370","778.320","2026-12-23"],["21:01","773.280","773.570","1566","169502"],["09:00","778.000","778.200","100","169600"],["13:56","779.460","778.961","313","165531"]]);
        """;
        var (shfePoints, shfePreClose) = GoldDataClient.ParseSinaInnerMinLine(innerMin, new DateTime(2026, 12, 23, 15, 0, 0));
        Assert.Equal(778.32, shfePreClose, 6);
        Assert.Equal(4, shfePoints.Count);
        Assert.Equal(new DateTime(2026, 12, 22, 21, 0, 0), shfePoints[0].Time);
        Assert.Equal(773.86, shfePoints[0].Price, 6);
        Assert.Equal(new DateTime(2026, 12, 23, 9, 0, 0), shfePoints[2].Time);
        Assert.Equal(new DateTime(2026, 12, 23, 13, 56, 0), shfePoints[3].Time);
    }

    [Fact]
    public void Fed_h10_parser_reads_nominal_broad_dollar_series()
    {
        var bytes = BuildH10Zip();
        var points = GoldDataClient.ParseFedH10BroadDollar(bytes);
        Assert.Equal(3, points.Count);
        Assert.Equal(new DateTime(2026, 12, 16), points[0].Date);
        Assert.Equal(124.5, points[0].Value, 6);
        Assert.Equal(new DateTime(2026, 12, 18), points[2].Date);
        Assert.Equal(125.8799, points[2].Value, 6);
        Assert.Empty(GoldDataClient.ParseFedH10BroadDollar([]));
    }

    [Fact]
    public void Wgc_parser_reads_quarterly_central_bank_demand()
    {
        const string html = "<div data-chart-data-endpoint=\"https://fsapi.gold.org/api/v11/charts/supply-and-demand/44\"></div>";
        Assert.Equal("https://fsapi.gold.org/api/v11/charts/supply-and-demand/44",
            GoldDataClient.ExtractWgcSupplyDemandEndpoint(html));
        Assert.Null(GoldDataClient.ExtractWgcSupplyDemandEndpoint("<div data-chart-data-endpoint=\"https://fsapi.gold.org/api/v11/charts/other/1\"></div>"));
        Assert.Null(GoldDataClient.ExtractWgcSupplyDemandEndpoint(""));

        var json = """
        {"chartData":{"Demand_Quarterly":{
          "categories":["Q4 '25","Q1 '26","Q2 '26","Q3 '26","bad"],
          "series":[
            {"name":"Jewellery","data":[1,2,3,4,5]},
            {"name":"Central banks","data":[209.88,57.68,296.31,321.22,null]}
          ]}}}
        """;
        var points = GoldDataClient.ParseWgcCentralBankDemand(json);
        Assert.Equal(4, points.Count);
        Assert.Equal(new DateTime(2025, 12, 31), points[0].Date);
        Assert.Equal(209.88, points[0].Value, 6);
        Assert.Equal(new DateTime(2026, 3, 31), points[1].Date);
        Assert.Equal(321.22, points[3].Value, 6);
        Assert.Equal(new DateTime(2026, 9, 30), points[3].Date);
        Assert.Empty(GoldDataClient.ParseWgcCentralBankDemand("{}"));
    }

    [Fact]
    public void Imf_cpi_parser_reads_monthly_observations()
    {
        const string xml = """
        <StructureSpecificData xmlns="http://www.sdmx.org/resources/sdmxml/schemas/v2_1/message">
          <DataSet>
            <Obs TIME_PERIOD="2010-M01" OBS_VALUE="100.0"/>
            <Obs TIME_PERIOD="2026-M11" OBS_VALUE="154.1075551866383"/>
            <Obs TIME_PERIOD="2026-M12" OBS_VALUE=""/>
            <Obs TIME_PERIOD="bad" OBS_VALUE="1"/>
            <Obs TIME_PERIOD="2026-M13" OBS_VALUE="1"/>
          </DataSet>
        </StructureSpecificData>
        """;
        var points = GoldDataClient.ParseUsCpiXml(xml);
        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2010, 1, 1), points[0].Date);
        Assert.Equal(new DateTime(2026, 11, 1), points[1].Date);
        Assert.Equal(154.1075551866383, points[1].Value, 9);
        Assert.Empty(GoldDataClient.ParseUsCpiXml("<not-xml"));
    }

    [Fact]
    public void Gpr_parser_rejects_empty_input()
    {
        Assert.Empty(GoldDataClient.ParseGprWorkbook([]));
    }

    [Fact]
    public void Spdr_parser_turns_monthly_holdings_into_net_flows()
    {
        var bytes = BuildSpdrWorkbook();
        var holdings = GoldDataClient.ParseSpdrGldHoldings(bytes);
        Assert.Equal(7, holdings.Count);
        Assert.Equal(new DateTime(2026, 12, 22), holdings[^1].Date);
        Assert.Equal(1020, holdings[^1].Tonnes, 6);

        var flows = GoldDataClient.ParseSpdrGldMonthlyFlows(bytes, new DateTime(2026, 12, 23));
        Assert.Equal(2, flows.Count);
        Assert.Equal(new DateTime(2026, 10, 31), flows[0].Date);
        Assert.Equal(10, flows[0].Value, 6);
        Assert.Equal(new DateTime(2026, 11, 30), flows[1].Date);
        Assert.Equal(10, flows[1].Value, 6);

        var completed = GoldDataClient.ParseSpdrGldMonthlyFlows(bytes, new DateTime(2027, 1, 15));
        Assert.Equal(3, completed.Count);
        Assert.Equal(20, completed[2].Value, 6);
    }

    [Fact]
    public void Tradingster_parser_reads_weekly_cftc_net_long()
    {
        const string html = """
        <html><script>
        var dataNet = [
        { date: new Date('2016-12-27'), Commercial: -120967, NonCommercial: 98343, NonRept: 22624, open: 260000 },
        { date: new Date('2026-12-16'), Commercial: -190375, NonCommercial: 168557, NonRept: 21818, open: 365321 }
        ];
        var dataLong = [];
        </script></html>
        """;
        var points = GoldDataClient.ParseTradingsterCftc(html);
        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2016, 12, 27), points[0].Date);
        Assert.Equal(98343, points[0].Value, 6);
        Assert.Equal(new DateTime(2026, 12, 16), points[1].Date);
        Assert.Equal(168557, points[1].Value, 6);
        Assert.Empty(GoldDataClient.ParseTradingsterCftc("<html></html>"));
    }

    [Fact]
    public void Aisc_parsers_rebuild_quarterly_cost_levels()
    {
        const string json = """
        {"ok":true,"mode":"pct","series":[{"id":210,"slug":"cost-aisc","name":"全球黄金AISC成本","points":[["2012-03-31",0],["2012-06-30",9.25],["2026-03-31",93.156],["2026-06-30",108.194]]}]}
        """;
        var raw = GoldDataClient.ParseAiscSeriesPoints(json);
        Assert.Equal(4, raw.Count);
        Assert.Equal(new DateTime(2012, 3, 31), raw[0].Date);
        Assert.Equal(108.194, raw[3].Pct, 6);

        const string html = """
        <div><span class="xau-stat-label">最新季度AISC</span><span class="xau-stat-val">$1,929.54</span></div>
        <table>
        <tr><td>Q2 2026</td><td>1,929.54</td><td class="xau-trade-up">+7.79%</td></tr>
        <tr><td>Q1 2026</td><td>1,790.17</td></tr>
        </table>
        """;
        var latest = GoldDataClient.ParseAiscLatestQuarter(html);
        Assert.Equal(new DateTime(2026, 6, 30), latest.QuarterEnd);
        Assert.Equal(1929.54, latest.Value, 6);
        Assert.Equal(1929.54, GoldDataClient.ParseAiscHeadlineValue(html), 6);

        var levels = GoldDataClient.ParseGoldAiscSeries(json, html);
        Assert.Equal(4, levels.Count);
        Assert.Equal(new DateTime(2012, 3, 31), levels[0].Date);
        Assert.Equal(926.80, levels[0].Value, 2);
        Assert.Equal(1012.53, levels[1].Value, 2);
        Assert.Equal(new DateTime(2026, 6, 30), levels[^1].Date);
        Assert.Equal(1929.54, levels[^1].Value, 2);

        // Page quarter not present in the API series → reject rather than mis-scale.
        Assert.Empty(GoldDataClient.ParseGoldAiscSeries(json, "<table><td>Q3 2026</td><td>1,950.00</td></table>"));
        Assert.Empty(GoldDataClient.ParseGoldAiscSeries("", html));
        Assert.Empty(GoldDataClient.ParseAiscSeriesPoints("not json"));
    }

    [Fact]
    public void Gold_analytics_weights_assigned_to_93_percent_and_respect_directions()
    {
        var sum = GoldValuationAnalytics.RealYieldWeight + GoldValuationAnalytics.DollarIndexWeight +
                  GoldValuationAnalytics.GoldOilWeight + GoldValuationAnalytics.CentralBankWeight +
                  GoldValuationAnalytics.GeopoliticalRiskWeight + GoldValuationAnalytics.GoldCopperWeight +
                  GoldValuationAnalytics.RealGoldPriceWeight + GoldValuationAnalytics.GoldAiscRatioWeight +
                  GoldValuationAnalytics.EtfFlowWeight + GoldValuationAnalytics.CftcWeight +
                  GoldValuationAnalytics.TrendDeviationWeight;
        Assert.Equal(0.93, sum, 10);
        Assert.Equal(GoldValuationAnalytics.AssignedWeightTotal, sum, 10);
        Assert.Equal(0.07, GoldValuationAnalytics.UnassignedWeight, 10);
        Assert.Equal(1.0, sum + GoldValuationAnalytics.UnassignedWeight, 10);
        Assert.Equal(0.25, GoldValuationAnalytics.RealYieldWeight, 10);
        Assert.Equal(0.15, GoldValuationAnalytics.DollarIndexWeight, 10);
        Assert.Equal(0.10, GoldValuationAnalytics.GoldOilWeight, 10);
        Assert.Equal(0.02, GoldValuationAnalytics.CentralBankWeight, 10);
        Assert.Equal(0.03, GoldValuationAnalytics.GeopoliticalRiskWeight, 10);
        Assert.Equal(0.05, GoldValuationAnalytics.GoldCopperWeight, 10);
        Assert.Equal(0.05, GoldValuationAnalytics.RealGoldPriceWeight, 10);
        Assert.Equal(0.15, GoldValuationAnalytics.GoldAiscRatioWeight, 10);
        Assert.Equal(0.05, GoldValuationAnalytics.EtfFlowWeight, 10);
        Assert.Equal(0.04, GoldValuationAnalytics.CftcWeight, 10);
        Assert.Equal(0.04, GoldValuationAnalytics.TrendDeviationWeight, 10);

        var inputs = BuildSyntheticInputs();
        var result = GoldValuationAnalytics.Analyze(inputs);
        Assert.True(result.HasScore);
        Assert.Equal(11, result.Indicators.Count);
        Assert.Equal(11, result.Indicators.Count(x => x.EffectiveWeight > 0));
        Assert.Equal(1.0, result.Indicators.Sum(x => x.EffectiveWeight), 10);
        Assert.All(result.Indicators, x =>
            Assert.InRange(x.EffectiveWeight, x.Weight / 0.93 - 1e-9, x.Weight / 0.93 + 1e-9));
        Assert.DoesNotContain(result.Indicators, x => x.Key == "us_epu" || x.Key == "gold_silver_ratio");

        var realYield = result.Find(GoldIndicatorKeys.RealYield)!;
        Assert.True(realYield.Invert);
        Assert.Equal(GoldFrequency.Daily, realYield.Frequency);
        Assert.True(realYield.HeatScore > 95, $"real yield heat={realYield.HeatScore}");
        var dxy = result.Find(GoldIndicatorKeys.DollarIndex)!;
        Assert.True(dxy.Invert);
        Assert.True(dxy.HeatScore < 5, $"dxy heat={dxy.HeatScore}");
        Assert.True(result.Find(GoldIndicatorKeys.GoldOilRatio)!.HeatScore > 95);
        Assert.True(result.Find(GoldIndicatorKeys.GoldCopperRatio)!.HeatScore > 95,
            $"gold copper heat={result.Find(GoldIndicatorKeys.GoldCopperRatio)!.HeatScore}");

        // 央行净购金与地缘风险「越高越冷」：最新值处于窗口高位 → 热度接近 0。
        var centralBank = result.Find(GoldIndicatorKeys.CentralBankBuying)!;
        Assert.True(centralBank.Invert);
        Assert.Equal(GoldFrequency.Quarterly, centralBank.Frequency);
        Assert.True(centralBank.HeatScore < 5, $"central bank heat={centralBank.HeatScore}");
        var gpr = result.Find(GoldIndicatorKeys.GeopoliticalRisk)!;
        Assert.True(gpr.Invert);
        Assert.Equal(GoldFrequency.Monthly, gpr.Frequency);
        Assert.True(gpr.HeatScore < 5, $"gpr heat={gpr.HeatScore}");

        var aisc = result.Find(GoldIndicatorKeys.GoldAiscRatio)!;
        Assert.False(aisc.Invert);
        Assert.Equal(GoldFrequency.Daily, aisc.Frequency);
        Assert.True(aisc.HeatScore > 95, $"gold/aisc heat={aisc.HeatScore}");
        Assert.True(result.Find(GoldIndicatorKeys.RealGoldPrice)!.HeatScore > 95);
        Assert.True(result.Find(GoldIndicatorKeys.EtfFlow)!.HeatScore > 95);
        Assert.True(result.Find(GoldIndicatorKeys.CftcNetLong)!.HeatScore > 95);
        Assert.Equal(GoldFrequency.Weekly, result.Find(GoldIndicatorKeys.CftcNetLong)!.Frequency);
        Assert.True(result.Find(GoldIndicatorKeys.TrendDeviation)!.HeatScore > 95,
            $"trend heat={result.Find(GoldIndicatorKeys.TrendDeviation)!.HeatScore}");

        var manual = result.Indicators.Sum(x => x.EffectiveWeight * x.HeatScore);
        Assert.Equal(manual, result.Temperature!.Value, 8);
        Assert.InRange(result.Temperature.Value, 0, 100);

        var history = GoldValuationAnalytics.BuildHistory(inputs);
        Assert.True(history.Count > 100);
        Assert.True(history.Zip(history.Skip(1), (a, b) => b.Date >= a.Date).All(ok => ok));
        Assert.All(history, p => Assert.InRange(p.Score, 0, 100));
        Assert.Equal(inputs.GoldDaily[^1].Date.Date, history[^1].Date);
        Assert.InRange(history[^1].Score - result.Temperature.Value, -0.01, 0.01);
    }

    [Fact]
    public void Gold_analytics_renormalises_when_an_indicator_is_missing()
    {
        var inputs = BuildSyntheticInputs();
        inputs.WtiOil = [];
        var result = GoldValuationAnalytics.Analyze(inputs);
        Assert.True(result.HasScore);
        Assert.Equal(10, result.Indicators.Count);
        Assert.Null(result.Find(GoldIndicatorKeys.GoldOilRatio));
        Assert.Equal(1.0, result.Indicators.Sum(x => x.EffectiveWeight), 10);
        Assert.True(result.Find(GoldIndicatorKeys.RealYield)!.EffectiveWeight >
                    GoldValuationAnalytics.RealYieldWeight / GoldValuationAnalytics.AssignedWeightTotal);

        inputs.GeopoliticalRisk = [];
        inputs.UsCpi = [];
        inputs.EtfFlow = [];
        inputs.CftcNetLong = [];
        inputs.CentralBankDemand = [];
        inputs.Copper = [];
        inputs.Aisc = [];
        var low = GoldValuationAnalytics.Analyze(inputs);
        Assert.True(low.HasScore);
        Assert.Equal(3, low.Indicators.Count);
        Assert.Equal(1.0, low.Indicators.Sum(x => x.EffectiveWeight), 10);
        Assert.Empty(GoldValuationAnalytics.BuildHistory(inputs));
    }

    private static byte[] BuildH10Zip()
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(zip, "H10_data.xml",
                """
                <message:Message xmlns:message="http://www.federalreserve.gov/structure/compact/common"
                                 xmlns:kf="http://www.federalreserve.gov/structure/compact/H10_H10"
                                 xmlns:frb="http://www.federalreserve.gov/structure/compact/common">
                  <message:DataSet>
                    <kf:Series CURRENCY="NA" FREQ="9" FX="AFE" SERIES_NAME="JRXWTFN_N.B">
                      <frb:Obs OBS_STATUS="A" OBS_VALUE="119.5" TIME_PERIOD="2026-12-18" />
                    </kf:Series>
                    <kf:Series CURRENCY="NA" FREQ="9" FX="BRD" SERIES_NAME="JRXWTFB_N.B">
                      <frb:Obs OBS_STATUS="A" OBS_VALUE="124.5" TIME_PERIOD="2026-12-16" />
                      <frb:Obs OBS_STATUS="A" OBS_VALUE="125.0" TIME_PERIOD="2026-12-17" />
                      <frb:Obs OBS_STATUS="A" OBS_VALUE="-9999" TIME_PERIOD="2026-12-19" />
                      <frb:Obs OBS_STATUS="A" OBS_VALUE="125.8799" TIME_PERIOD="2026-12-18" />
                    </kf:Series>
                    <kf:Series CURRENCY="NA" FREQ="9" FX="BRD" SERIES_NAME="JRXWTFB_N.M">
                      <frb:Obs OBS_STATUS="A" OBS_VALUE="122.0" TIME_PERIOD="2026-11-30" />
                    </kf:Series>
                  </message:DataSet>
                </message:Message>
                """);
        }
        return memory.ToArray();
    }

    private static byte[] BuildSpdrWorkbook()
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(zip, "xl/worksheets/sheet1.xml",
                """
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>
                <row r="1"><c r="A1" t="inlineStr"><is><t>Date</t></is></c><c r="B1" t="inlineStr"><is><t>Tonnes of Gold</t></is></c></row>
                <row r="2"><c r="A2" t="inlineStr"><is><t>30-Sep-2026</t></is></c><c r="B2"><v>980</v></c></row>
                <row r="3"><c r="A3" t="inlineStr"><is><t>15-Oct-2026</t></is></c><c r="B3"><v>985</v></c></row>
                <row r="4"><c r="A4" t="inlineStr"><is><t>31-Oct-2026</t></is></c><c r="B4"><v>990</v></c></row>
                <row r="5"><c r="A5" t="inlineStr"><is><t>02-Nov-2026</t></is></c><c r="B5"><v>995</v></c></row>
                <row r="6"><c r="A6" t="inlineStr"><is><t>30-Nov-2026</t></is></c><c r="B6"><v>1000</v></c></row>
                <row r="7"><c r="A7" t="inlineStr"><is><t>15-Dec-2026</t></is></c><c r="B7"><v>1010</v></c></row>
                <row r="8"><c r="A8" t="inlineStr"><is><t>22-Dec-2026</t></is></c><c r="B8"><v>1020</v></c></row>
                </sheetData></worksheet>
                """);
        }
        return memory.ToArray();
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static GoldInputs BuildSyntheticInputs()
    {
        var inputs = new GoldInputs();
        var start = new DateTime(2020, 1, 1);
        var last = new DateTime(2026, 12, 22);
        var index = 0;
        var week = 0;
        for (var date = start; date <= last; date = date.AddDays(1))
        {
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            index++;
            // Slow drift plus a late spike so the last price is the window high.
            var gold = 1000 + index * 0.1;
            if (index > 1750) gold += (index - 1750) * 5.0;
            inputs.GoldDaily.Add(new GoldPricePoint(date, gold));
            inputs.WtiOil.Add(new GoldIndicatorPoint(date, 50));
            inputs.Copper.Add(new GoldIndicatorPoint(date, 4));
            inputs.DollarIndex.Add(new GoldIndicatorPoint(date, date == last ? 120 : 100));
            inputs.RealYield.Add(new GoldIndicatorPoint(date, date == last ? 0.2 : 2.0));
            if (date.DayOfWeek == DayOfWeek.Friday || date == last)
            {
                week++;
                inputs.CftcNetLong.Add(new GoldIndicatorPoint(date, date == last ? 500000 : 100000 + week));
            }
        }
        for (var month = new DateTime(2020, 1, 1); month <= new DateTime(2026, 12, 1); month = month.AddMonths(1))
        {
            var m = (month.Year - 2020) * 12 + month.Month;
            inputs.GeopoliticalRisk.Add(new GoldIndicatorPoint(month, month == new DateTime(2026, 12, 1) ? 400 : 90 + m * 0.2));
            inputs.UsCpi.Add(new GoldIndicatorPoint(month, 150));
            inputs.EtfFlow.Add(new GoldIndicatorPoint(month, month == new DateTime(2026, 12, 1) ? 200 : 10 + m * 0.01));
        }
        for (var quarter = new DateTime(2020, 3, 1); quarter <= new DateTime(2026, 12, 1); quarter = quarter.AddMonths(3))
        {
            var q = (quarter.Year - 2020) * 4 + quarter.Month / 3;
            inputs.CentralBankDemand.Add(new GoldIndicatorPoint(quarter, quarter == new DateTime(2026, 12, 1) ? 400 : 100 + q));
            var quarterEnd = new DateTime(quarter.Year, quarter.Month, DateTime.DaysInMonth(quarter.Year, quarter.Month));
            inputs.Aisc.Add(new GoldIndicatorPoint(quarterEnd, 800));
        }
        return inputs;
    }
}
