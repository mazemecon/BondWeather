using System.IO.Compression;
using System.Text;
using BondWeather.Core.Analytics;
using BondWeather.Core.Data;
using BondWeather.Core.Models;

namespace BondWeather.Core.Tests;

public class GoldTests
{
    [Fact]
    public void Gold_parsers_read_kline_trends_treasury_epu_and_imf_series()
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

        var treasury = GoldDataClient.ParseTreasuryRealYieldCsv(
            "Date,\"5 YR\",\"7 YR\",\"10 YR\",\"20 YR\"\n12/22/2026,2.70,2.77,2.86,3.11\n12/21/2026,2.73,2.79,2.87,3.11\n12/18/2026,2.69,2.76,,\n");
        Assert.Equal(2, treasury.Count);
        Assert.Equal(new DateTime(2026, 12, 21), treasury[0].Date);
        Assert.Equal(2.87, treasury[0].Value, 6);
        Assert.Equal(2.86, treasury[1].Value, 6);

        var epu = GoldDataClient.ParseUsEpuCsv(
            "\uFEFFYear,Month,News_Based_Policy_Uncert_Index\n2026,10,188.77171\n2026,11,236.40282\nbad,row\n");
        Assert.Equal(2, epu.Count);
        Assert.Equal(new DateTime(2026, 11, 1), epu[1].Date);
        Assert.Equal(236.40282, epu[1].Value, 5);

        var imf = GoldDataClient.ParseImfGoldReserves(
            """{"series":{"docs":[{"period":["2025-05","2025-06","2025-07"],"value":[73.83,73.9,null]}]}}""");
        Assert.Equal(2, imf.Count);
        Assert.Equal(new DateTime(2025, 6, 1), imf[1].Date);
        Assert.Equal(7390, imf[1].Value, 6);
    }

    [Fact]
    public void Safe_gold_workbook_parser_takes_every_second_ounce_cell()
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            var strings = new[] { "4.黄金", "7419万盎司", "7419万盎司", "7422万盎司", "7422万盎司", "7438万盎司", "7438万盎司" };
            var shared = new StringBuilder();
            shared.Append("<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            foreach (var s in strings) shared.Append("<si><t>").Append(s).Append("</t></si>");
            shared.Append("</sst>");
            WriteEntry(zip, "xl/sharedStrings.xml", shared.ToString());
            WriteEntry(zip, "xl/worksheets/sheet1.xml",
                """
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>
                <row r="1"><c r="A1" t="s"><v>0</v></c></row>
                <row r="2"><c r="B2" t="s"><v>1</v></c><c r="C2" t="s"><v>2</v></c><c r="D2" t="s"><v>3</v></c><c r="E2" t="s"><v>4</v></c><c r="F2" t="s"><v>5</v></c><c r="G2" t="s"><v>6</v></c></row>
                </sheetData></worksheet>
                """);
        }
        var monthly = GoldDataClient.ParseSafeGoldWorkbook(memory.ToArray());
        Assert.Equal([7419, 7422, 7438], monthly);
    }

    [Fact]
    public void Gold_analytics_weights_sum_to_one_and_respect_directions()
    {
        var sum = GoldValuationAnalytics.RealYieldWeight + GoldValuationAnalytics.DollarIndexWeight +
                  GoldValuationAnalytics.GoldOilWeight + GoldValuationAnalytics.GoldCopperWeight +
                  GoldValuationAnalytics.CentralBankWeight + GoldValuationAnalytics.EpuWeight;
        Assert.Equal(1.0, sum, 10);
        Assert.Equal(0.30, GoldValuationAnalytics.RealYieldWeight, 10);
        Assert.Equal(0.20, GoldValuationAnalytics.DollarIndexWeight, 10);
        Assert.Equal(0.10, GoldValuationAnalytics.GoldOilWeight, 10);
        Assert.Equal(0.10, GoldValuationAnalytics.GoldCopperWeight, 10);
        Assert.Equal(0.15, GoldValuationAnalytics.CentralBankWeight, 10);
        Assert.Equal(0.15, GoldValuationAnalytics.EpuWeight, 10);

        var inputs = BuildSyntheticInputs();
        var result = GoldValuationAnalytics.Analyze(inputs);
        Assert.True(result.HasScore);
        Assert.Equal(6, result.Indicators.Count);
        Assert.Equal(6, result.Indicators.Count(x => x.EffectiveWeight > 0));

        var realYield = result.Find(GoldIndicatorKeys.RealYield)!;
        Assert.True(realYield.Invert);
        Assert.True(realYield.HeatScore > 95, $"real yield heat={realYield.HeatScore}");
        var dxy = result.Find(GoldIndicatorKeys.DollarIndex)!;
        Assert.True(dxy.Invert);
        Assert.True(dxy.HeatScore < 5, $"dxy heat={dxy.HeatScore}");
        Assert.True(result.Find(GoldIndicatorKeys.GoldOilRatio)!.HeatScore > 95);
        Assert.True(result.Find(GoldIndicatorKeys.GoldCopperRatio)!.HeatScore > 95);
        Assert.True(result.Find(GoldIndicatorKeys.CentralBankBuying)!.HeatScore > 80);
        Assert.True(result.Find(GoldIndicatorKeys.UsEpu)!.HeatScore > 95);

        var manual = result.Indicators.Sum(x => x.EffectiveWeight * x.HeatScore);
        Assert.Equal(manual, result.Temperature!.Value, 8);
        Assert.InRange(result.Temperature.Value, 0, 100);

        var history = GoldValuationAnalytics.BuildHistory(inputs);
        Assert.True(history.Count > 100);
        Assert.True(history.Zip(history.Skip(1), (a, b) => b.Date > a.Date).All(ok => ok));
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
        Assert.Equal(5, result.Indicators.Count);
        Assert.Null(result.Find(GoldIndicatorKeys.GoldOilRatio));
        Assert.Equal(1.0, result.Indicators.Sum(x => x.EffectiveWeight), 10);
        Assert.True(result.Find(GoldIndicatorKeys.RealYield)!.EffectiveWeight >
                    GoldValuationAnalytics.RealYieldWeight);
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
        for (var date = start; date <= last; date = date.AddDays(1))
        {
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            index++;
            var gold = 1000 + index;
            inputs.GoldDaily.Add(new GoldPricePoint(date, gold));
            inputs.WtiOil.Add(new GoldIndicatorPoint(date, 50));
            inputs.Copper.Add(new GoldIndicatorPoint(date, 5));
            inputs.DollarIndex.Add(new GoldIndicatorPoint(date, date == last ? 120 : 100));
            inputs.RealYield.Add(new GoldIndicatorPoint(date, date == last ? 0.2 : 2.0));
        }
        for (var month = new DateTime(2020, 1, 1); month <= new DateTime(2026, 11, 1); month = month.AddMonths(1))
        {
            inputs.UsEpu.Add(new GoldIndicatorPoint(month, month == new DateTime(2026, 11, 1) ? 300 : 100));
            // Reserves rise by 1 each month; the last month buys 50 => biggest monthly purchase.
            var i = (month.Year - 2020) * 12 + month.Month;
            var level = 5000 + i;
            if (month == new DateTime(2026, 11, 1)) level += 50;
            inputs.GoldReserves.Add(new GoldIndicatorPoint(month, level));
        }
        return inputs;
    }
}
