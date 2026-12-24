using System.Globalization;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// 易方达指数直通车 (www.etf.com.cn) public index-valuation files. The site publishes
/// two static JSON files per covered index on its CDN:
///   index_valuation_percentile_{code}.json — daily PE(TTM) and PB(LF) series
///   index_dividend_ratio_{code}.json       — daily dividend yield (%) series
/// Coverage: h30269, 931446, 930955, 932422 and HSSCSOY. SPCLLHCP has no files
/// (both answer 404) and is served by <see cref="XushiluValuationClient"/>.
/// The source's own precomputed percentile columns are ignored: percentiles are
/// recomputed in <c>DividendValuationAnalytics</c> from the raw series so every index
/// and indicator follows the same 10-year window definition.
/// </summary>
public sealed class EfIndexValuationClient
{
    public const string CdnRoot = "https://cdn.efunds.com.cn/etf-net/";
    private const string Referer = "https://www.etf.com.cn/";

    private readonly HttpClient _http;

    public EfIndexValuationClient(HttpClient http) => _http = http;

    /// <summary>
    /// Fetch the PE / PB / PS / P/CF / dividend-yield series for one index code. A
    /// missing file (404) leaves just that series empty; network failures propagate
    /// so the session can keep the cached values and report a refresh failure.
    /// </summary>
    public async Task<DividendSeriesBundle> GetSeriesAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return new DividendSeriesBundle();
        var c = Uri.EscapeDataString(code.Trim());
        var valuationTask = TryGetTextAsync($"index_valuation_percentile_{c}.json", ct);
        var dividendTask = TryGetTextAsync($"index_dividend_ratio_{c}.json", ct);
        await Task.WhenAll(valuationTask, dividendTask);

        var (pe, pb, ps, cashFlow) = valuationTask.Result is { } valuationJson
            ? ParseValuationSeries(valuationJson)
            : ([], [], [], []);
        var dividendYield = dividendTask.Result is { } dividendJson
            ? ParseDividendRatio(dividendJson)
            : [];

        return new DividendSeriesBundle
        {
            PeSeries = pe,
            PbSeries = pb,
            PsSeries = ps,
            CashFlowSeries = cashFlow,
            DividendYieldSeries = dividendYield,
        };
    }

    /// <summary>
    /// Fetch the quarterly financial-indicator series (ROE and net-profit YoY growth)
    /// for one index code. Used by the 成长 page's ROE and PEG indicators; the file is
    /// published for A-share CSI indices only, so a 404 leaves both series empty.
    /// </summary>
    public async Task<GrowthFinancialSeries> GetFinancialSeriesAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return GrowthFinancialSeries.Empty;
        var c = Uri.EscapeDataString(code.Trim());
        var json = await TryGetTextAsync($"index_financial_indicator_{c}.json", ct);
        return json is null ? GrowthFinancialSeries.Empty : ParseFinancialIndicator(json);
    }

    /// <summary>Parse the daily PE(TTM) / PB(LF) file (rows: trdDt, pETtm, pBLf).</summary>
    public static (IReadOnlyList<DividendMetricPoint> Pe, IReadOnlyList<DividendMetricPoint> Pb) ParseValuationPercentile(string json)
    {
        var (pe, pb, _, _) = ParseValuationSeries(json);
        return (pe, pb);
    }

    /// <summary>
    /// Parse the daily valuation file: PE(TTM) `pETtm`, PB(LF) `pBLf`, PS(TTM) `pSTtm`
    /// and price-to-cash-flow TTM `pCFTtm`. Each series is ascending by date and keeps
    /// only positive finite values.
    /// </summary>
    public static (IReadOnlyList<DividendMetricPoint> Pe, IReadOnlyList<DividendMetricPoint> Pb,
        IReadOnlyList<DividendMetricPoint> Ps, IReadOnlyList<DividendMetricPoint> CashFlow) ParseValuationSeries(string json)
    {
        var pe = new List<DividendMetricPoint>();
        var pb = new List<DividendMetricPoint>();
        var ps = new List<DividendMetricPoint>();
        var cashFlow = new List<DividendMetricPoint>();
        foreach (var row in EnumerateRows(json))
        {
            if (!TryGetDate(row, "trdDt", out var date)) continue;
            var peValue = PositiveOrNull(row, "pETtm");
            if (peValue is not null) pe.Add(new DividendMetricPoint(date, peValue.Value));
            var pbValue = PositiveOrNull(row, "pBLf");
            if (pbValue is not null) pb.Add(new DividendMetricPoint(date, pbValue.Value));
            var psValue = PositiveOrNull(row, "pSTtm");
            if (psValue is not null) ps.Add(new DividendMetricPoint(date, psValue.Value));
            var cfValue = PositiveOrNull(row, "pCFTtm");
            if (cfValue is not null) cashFlow.Add(new DividendMetricPoint(date, cfValue.Value));
        }
        return (Normalize(pe), Normalize(pb), Normalize(ps), Normalize(cashFlow));
    }

    /// <summary>
    /// Parse the quarterly financial-indicator file (rows: trdDt, rOE, netProfitYoy).
    /// ROE and net-profit YoY growth are kept as report-date points; invalid rows are
    /// skipped and each series keeps one point per report date (last row wins).
    /// </summary>
    public static GrowthFinancialSeries ParseFinancialIndicator(string json)
    {
        var roe = new List<DividendMetricPoint>();
        var growth = new List<DividendMetricPoint>();
        foreach (var row in EnumerateRows(json))
        {
            if (!TryGetDate(row, "trdDt", out var date)) continue;
            var roeValue = NumberOrNull(row, "rOE");
            if (roeValue is not null) roe.Add(new DividendMetricPoint(date, roeValue.Value));
            var growthValue = NumberOrNull(row, "netProfitYoy");
            if (growthValue is not null) growth.Add(new DividendMetricPoint(date, growthValue.Value));
        }
        return new GrowthFinancialSeries(Normalize(roe), Normalize(growth));
    }

    /// <summary>Parse the daily dividend-yield file (rows: trdDt, dividendYield in percent).</summary>
    public static IReadOnlyList<DividendMetricPoint> ParseDividendRatio(string json)
    {
        var points = new List<DividendMetricPoint>();
        foreach (var row in EnumerateRows(json))
        {
            if (!TryGetDate(row, "trdDt", out var date)) continue;
            var value = PositiveOrNull(row, "dividendYield");
            if (value is not null) points.Add(new DividendMetricPoint(date, value.Value));
        }
        return Normalize(points);
    }

    private async Task<string?> TryGetTextAsync(string fileName, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, CdnRoot + fileName);
        request.Headers.Referrer = new Uri(Referer);
        request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadAsStringAsync(ct);
    }

    private static IEnumerable<JsonElement> EnumerateRows(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) yield break;
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            yield break;
        }
        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array) yield break;
            foreach (var row in doc.RootElement.EnumerateArray())
                if (row.ValueKind == JsonValueKind.Object) yield return row.Clone();
        }
    }

    private static bool TryGetDate(JsonElement row, string property, out DateTime date)
    {
        date = default;
        if (!row.TryGetProperty(property, out var element) || element.ValueKind != JsonValueKind.String) return false;
        var text = element.GetString();
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return true;
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static double? PositiveOrNull(JsonElement row, string property)
    {
        var value = NumberOrNull(row, property);
        return value is > 0 ? value : null;
    }

    private static double? NumberOrNull(JsonElement row, string property)
    {
        if (!row.TryGetProperty(property, out var element) || element.ValueKind != JsonValueKind.Number) return null;
        if (!element.TryGetDouble(out var value) || double.IsNaN(value) || double.IsInfinity(value)) return null;
        return value;
    }

    /// <summary>Ascending by date, one observation per calendar day (last row wins).</summary>
    private static IReadOnlyList<DividendMetricPoint> Normalize(List<DividendMetricPoint> points)
    {
        if (points.Count == 0) return [];
        var byDate = new Dictionary<DateTime, double>(points.Count);
        foreach (var p in points) byDate[p.Date.Date] = p.Value;
        return byDate.OrderBy(x => x.Key).Select(x => new DividendMetricPoint(x.Key, x.Value)).ToList();
    }
}
