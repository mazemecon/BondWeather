using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// Public ChinaMoney (CFETS) endpoints:
///  - CbtPri: latest interbank cash-bond transactions (yield, signed BP change, remaining term).
///  - BondDetailInfo: bond type, issuer, coupon and rating, fetched only once per bond.
/// </summary>
public sealed class ChinaMoneyClient
{
    private const string LiveUrl = "https://www.chinamoney.com.cn/ags/ms/cm-u-md-bond/CbtPri";
    private const string DetailUrl = "https://www.chinamoney.com.cn/ags/ms/cm-u-bond-md/BondDetailInfo";
    // A normal Regex instance (not the source-generated regex type) keeps the
    // generated assembly and therefore the single-file exe byte-reproducible.
    private static readonly Regex TermRegex =
        new(@"^\s*([0-9]+(?:\.[0-9]+)?)\s*([YMD])", RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private readonly HttpClient _http;

    public ChinaMoneyClient(HttpClient http) => _http = http;

    public async Task<RawMarketFeed> GetLiveAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LiveUrl)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["flag"] = "1",
                ["lang"] = "cn",
                ["bondName"] = "",
            }),
        };
        request.Headers.Referrer = new Uri("https://www.chinamoney.com.cn/chinese/mkdatabond/");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync(ct);
        return ParseFeed(json);
    }

    public static RawMarketFeed ParseFeed(string json)
    {
        CmFeed? response;
        try
        {
            response = JsonSerializer.Deserialize<CmFeed>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("中国货币网返回了无法解析的行情数据。", ex);
        }

        if (response?.Records is null || response.Records.Count == 0)
            throw new InvalidOperationException("中国货币网返回了空的债券行情快照。");

        var parsed = new List<RawBondRecord>(response.Records.Count);
        foreach (var record in response.Records)
        {
            var code = Clean(record.DefinedCode);
            var name = Clean(record.Name);
            if (code.Length == 0 || name.Length == 0) continue;
            var yield = ParseNullableDouble(record.LatestYield);
            var change = ParseSignedYieldChange(record.BpDisplay, record.BpNum);
            parsed.Add(new RawBondRecord(
                code,
                Clean(record.BondCode),
                name,
                Clean(record.TermToMaturity),
                ParseRemainingYears(record.TermToMaturity),
                yield,
                change,
                ParseTradeTime(record.ShowDate)));
        }

        if (parsed.Count == 0)
            throw new InvalidOperationException("中国货币网行情中没有可用的债券记录。");

        var snapshotDate = parsed.Where(x => x.TradeTime is not null)
            .Select(x => x.TradeTime!.Value.Date)
            .DefaultIfEmpty(DateTime.MinValue)
            .Max();
        var current = snapshotDate == DateTime.MinValue
            ? parsed
            : parsed.Where(x => x.TradeTime is null || x.TradeTime.Value.Date == snapshotDate).ToList();
        if (current.Count == 0) current = parsed;

        var unique = new Dictionary<string, RawBondRecord>(StringComparer.Ordinal);
        foreach (var record in current) unique[record.DefinedCode] = record;
        var duplicates = current.Count - unique.Count;
        // Use the latest underlying trade timestamp, not the web server's clock:
        // at weekends / before the open the server clock is "now" while every
        // record still belongs to the previous trading day. The cutoff policy and
        // the UI snapshot label must both refer to the actual data session.
        var latestTrade = unique.Values
            .Where(x => x.TradeTime is not null)
            .Select(x => x.TradeTime!.Value)
            .DefaultIfEmpty(DateTime.MinValue)
            .Max();
        var sourceTime = latestTrade != DateTime.MinValue
            ? latestTrade
            : ParseServerTime(response.Head?.TimeText) ?? BeijingClock.Now;

        return new RawMarketFeed(sourceTime, unique.Values.ToList(), response.Records.Count, duplicates);
    }

    /// <summary>Fetch one bond's static metadata, or null when the endpoint has no usable detail.</summary>
    public async Task<BondMetadata?> GetMetadataAsync(
        string definedCode,
        string bondCode,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, DetailUrl)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["bondDefinedCode"] = definedCode,
            }),
        };
        request.Headers.Referrer = new Uri("https://www.chinamoney.com.cn/chinese/zqjc/");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        CmDetailResponse? payload;
        try
        {
            payload = await JsonSerializer.DeserializeAsync<CmDetailResponse>(stream, JsonOptions, ct);
        }
        catch (JsonException)
        {
            return null;
        }
        var b = payload?.Data?.BondBaseInfo;
        if (b is null || Clean(b.BondName).Length == 0) return null;
        return new BondMetadata(
            definedCode,
            bondCode,
            Clean(b.BondType),
            Clean(b.Issuer),
            ParseRating(b.CreditRatings),
            ParseNullableDouble(b.CouponRate),
            Clean(b.CouponFrequency));
    }

    public static double? ParseRemainingYears(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var match = TermRegex.Match(text);
        if (!match.Success) return null;
        if (!double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return null;
        var years = match.Groups[2].Value switch
        {
            "Y" => value,
            "M" => value / 12.0,
            "D" => value / 365.0,
            _ => double.NaN,
        };
        return years > 0 && !double.IsNaN(years) ? years : null;
    }

    /// <summary>
    /// The feed's bpNum carries the sign; bp is the rounded magnitude. When bp is
    /// exactly 0.00 the upstream sends bpNum=1 regardless of direction, so it is
    /// treated as an unchanged yield rather than a +1bp move.
    /// </summary>
    public static double? ParseSignedYieldChange(string? bpDisplay, double? bpNum)
    {
        var magnitude = ParseNullableDouble(bpDisplay);
        if (magnitude is null || bpNum is null) return null;
        if (magnitude.Value < 1e-12) return 0;
        return Math.CopySign(magnitude.Value, bpNum.Value == 0 ? 1 : bpNum.Value);
    }

    private static string ParseRating(List<CmRating>? ratings)
    {
        if (ratings is null) return "";
        foreach (var item in ratings)
        {
            var text = Clean(item.Rating);
            if (text.Length == 0) continue;
            var slash = text.IndexOf('/');
            var first = slash >= 0 ? text[..slash].Trim() : text;
            first = first.Replace("＋", "+").ToUpperInvariant();
            if (first.Length > 0 && first is not "---" and not "--") return first;
        }
        return "";
    }

    private static string Clean(string? value)
    {
        var s = (value ?? "").Trim().TrimEnd('\uFFFD');
        return s is "---" or "--" or "null" ? "" : s;
    }

    private static double? ParseNullableDouble(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim() is "---" or "--") return null;
        return double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static DateTime? ParseTradeTime(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var dt) ? dt : null;
    }

    private static DateTime? ParseServerTime(string? text) => ParseTradeTime(text);

    private sealed class CmFeed
    {
        [JsonPropertyName("head")] public CmHead? Head { get; set; }
        [JsonPropertyName("records")] public List<CmRecord>? Records { get; set; }
    }

    private sealed class CmHead
    {
        [JsonPropertyName("tstext")] public string? TimeText { get; set; }
    }

    private sealed class CmRecord
    {
        [JsonPropertyName("code")] public string? DefinedCode { get; set; }
        [JsonPropertyName("bondcode")] public string? BondCode { get; set; }
        [JsonPropertyName("abdAssetEncdShrtDesc")] public string? Name { get; set; }
        [JsonPropertyName("bp")] public string? BpDisplay { get; set; }
        [JsonPropertyName("bpNum")] public double? BpNum { get; set; }
        [JsonPropertyName("dmiLatestContraRate")] public string? LatestYield { get; set; }
        [JsonPropertyName("termToMaturity")] public string? TermToMaturity { get; set; }
        [JsonPropertyName("showDate")] public string? ShowDate { get; set; }
    }

    private sealed class CmDetailResponse
    {
        [JsonPropertyName("data")] public CmDetailData? Data { get; set; }
    }

    private sealed class CmDetailData
    {
        [JsonPropertyName("bondBaseInfo")] public CmBaseInfo? BondBaseInfo { get; set; }
    }

    private sealed class CmBaseInfo
    {
        [JsonPropertyName("bondName")] public string? BondName { get; set; }
        [JsonPropertyName("bondType")] public string? BondType { get; set; }
        [JsonPropertyName("entyFullName")] public string? Issuer { get; set; }
        [JsonPropertyName("parCouponRate")] public string? CouponRate { get; set; }
        [JsonPropertyName("couponFrqncy")] public string? CouponFrequency { get; set; }
        [JsonPropertyName("creditRateEntyList")] public List<CmRating>? CreditRatings { get; set; }
    }

    private sealed class CmRating
    {
        [JsonPropertyName("creditSubjectRating")] public string? Rating { get; set; }
    }
}
