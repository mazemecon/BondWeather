using System.Globalization;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// FundDB (韭圈儿 / funddb.cn) public index-valuation endpoint. Its detail payload
/// carries the latest PE / PB / dividend yield with their 10-year percentiles and
/// averages for the covered indices (h30269.CSI and 930955.CSI among our six).
/// Uncovered indices answer with empty or zero rows and are reported as "no data".
/// </summary>
public sealed class FundDbValuationClient
{
    private const string DetailUrl = "https://ai2.jiucaishuo.com/api/index-valuation/detail?code={0}";

    private readonly HttpClient _http;

    public FundDbValuationClient(HttpClient http) => _http = http;

    /// <summary>Fetch the valuation detail for one FundDB code; null when FundDB has no data.</summary>
    public async Task<DividendFundDbValuation?> GetValuationAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var url = string.Format(CultureInfo.InvariantCulture, DetailUrl, Uri.EscapeDataString(code));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Referrer = new Uri("https://funddb.cn/");
        request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"韭圈儿估值接口返回 HTTP {(int)response.StatusCode}。", null, response.StatusCode);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var parsed = ParseValuation(document.RootElement);
        return parsed.HasAny ? parsed : null;
    }

    /// <summary>
    /// Parse the detail payload: table[].{name, latest, percent, avg, has_percent}
    /// plus update_time ("yyyy-MM-dd"). Rows with non-positive latest values are
    /// treated as missing.
    /// </summary>
    public static DividendFundDbValuation ParseValuation(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return new DividendFundDbValuation();
        if (root.TryGetProperty("na", out var na) && na.ValueKind == JsonValueKind.True)
            return new DividendFundDbValuation();

        double? pe = null, pePct = null, pb = null, pbPct = null, pbAvg = null, dy = null, dyPct = null, dyAvg = null;
        if (root.TryGetProperty("table", out var table) && table.ValueKind == JsonValueKind.Array)
        {
            foreach (var row in table.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object) continue;
                var name = row.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String
                    ? n.GetString() ?? ""
                    : "";
                var latest = PositiveOrNull(row, "latest");
                if (latest is null) continue;
                var hasPercent = !row.TryGetProperty("has_percent", out var hp) || hp.ValueKind != JsonValueKind.False;
                var percent = hasPercent ? NumberOrNull(row, "percent") : null;
                var avg = NumberOrNull(row, "avg");
                switch (name)
                {
                    case "市盈率":
                        pe = latest; pePct = percent;
                        break;
                    case "市净率":
                        pb = latest; pbPct = percent; pbAvg = avg;
                        break;
                    case "股息率":
                        dy = latest; dyPct = percent; dyAvg = avg;
                        break;
                }
            }
        }

        DateTime? update = null;
        if (root.TryGetProperty("update_time", out var timeElement) && timeElement.ValueKind == JsonValueKind.String &&
            DateTime.TryParseExact(timeElement.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsedDate))
            update = parsedDate;

        return new DividendFundDbValuation
        {
            Pe = pe,
            PePercentile = pePct,
            Pb = pb,
            PbPercentile = pbPct,
            PbAverage = pbAvg,
            DividendYieldPct = dy,
            DividendYieldPercentile = dyPct,
            DividendYieldAverage = dyAvg,
            UpdateDate = update,
        };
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
}
