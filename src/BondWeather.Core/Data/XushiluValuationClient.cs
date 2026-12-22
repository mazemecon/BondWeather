using System.Globalization;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// 数息路 (xushilu.com) public index-valuation history API. It republishes the
/// 平安指数 (Ping An Index) valuation series and is the only public source found
/// for the S&amp;P China A-share large-cap dividend low-volatility 50 index
/// (SPCLLHCP): PE(TTM), PB and dividend yield (TTM). No ROE series is offered.
/// Endpoint:
///   GET https://xushilu.com/api/valuation/{code}/history?metric={metric}&amp;window=all
///   metric = pe_ttm | pb | dividend_yield_ttm
/// The returned series contains every calendar day (weekends/holidays are carried
/// forward, flagged <c>is_weekly</c>); all rows are kept so the sample matches the
/// source's own percentile statistics.
/// </summary>
public sealed class XushiluValuationClient
{
    private const string HistoryUrl = "https://xushilu.com/api/valuation/{0}/history?metric={1}&window=all";

    private readonly HttpClient _http;

    public XushiluValuationClient(HttpClient http) => _http = http;

    /// <summary>Fetch the PE / PB / dividend-yield series for one 数息路 code (e.g. SPCLLHCP).</summary>
    public async Task<DividendSeriesBundle> GetSeriesAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return new DividendSeriesBundle();
        var c = Uri.EscapeDataString(code.Trim());
        var peTask = GetMetricAsync(c, "pe_ttm", ct);
        var pbTask = GetMetricAsync(c, "pb", ct);
        var dyTask = GetMetricAsync(c, "dividend_yield_ttm", ct);
        await Task.WhenAll(peTask, pbTask, dyTask);
        return new DividendSeriesBundle
        {
            PeSeries = peTask.Result,
            PbSeries = pbTask.Result,
            DividendYieldSeries = dyTask.Result,
        };
    }

    private async Task<IReadOnlyList<DividendMetricPoint>> GetMetricAsync(string code, string metric, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, HistoryUrl, code, metric);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Referrer = new Uri("https://xushilu.com/valuation/" + code);
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return [];
        var json = await response.Content.ReadAsStringAsync(ct);
        return ParseHistory(json);
    }

    /// <summary>
    /// Parse a history payload: data.series[].{trade_date, value}. Ascending by date,
    /// one point per calendar day, positive finite values only.
    /// </summary>
    public static IReadOnlyList<DividendMetricPoint> ParseHistory(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return [];
        }
        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return [];
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) return [];
            if (!data.TryGetProperty("series", out var series) || series.ValueKind != JsonValueKind.Array) return [];
            var byDate = new Dictionary<DateTime, double>();
            foreach (var row in series.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object) continue;
                if (!row.TryGetProperty("trade_date", out var dateElement) || dateElement.ValueKind != JsonValueKind.String) continue;
                if (!row.TryGetProperty("value", out var valueElement) || valueElement.ValueKind != JsonValueKind.Number) continue;
                if (!DateTime.TryParse(dateElement.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
                if (!valueElement.TryGetDouble(out var value) || double.IsNaN(value) || double.IsInfinity(value) || value <= 0) continue;
                byDate[date.Date] = value;
            }
            return byDate.OrderBy(x => x.Key).Select(x => new DividendMetricPoint(x.Key, x.Value)).ToList();
        }
    }
}
