using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// Holds the embedded static bond catalogue (type, issuer, coupon, rating) plus
/// a small user-cache for bonds issued after this build. Static bond terms never
/// need to be downloaded again once present.
/// </summary>
public sealed class BondMetadataStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private readonly Dictionary<string, BondMetadata> _byDefinedCode = new(StringComparer.Ordinal);
    private readonly string? _extraCachePath;
    private int _extraCount;
    private int _dirty;

    public BondMetadataStore(string? extraCachePath = null)
    {
        _extraCachePath = extraCachePath;
        LoadEmbeddedSeed();
        if (!string.IsNullOrWhiteSpace(extraCachePath)) LoadExtraCache(extraCachePath);
    }

    public int SeedCount { get; private set; }
    public int Count => _byDefinedCode.Count;
    public int ExtraCount => _extraCount;

    public BondMetadata? Get(string definedCode) =>
        _byDefinedCode.TryGetValue(definedCode, out var value) ? value : null;

    public bool Contains(string definedCode) => _byDefinedCode.ContainsKey(definedCode);

    public int AddRange(IEnumerable<BondMetadata> items)
    {
        var added = 0;
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.DefinedCode)) continue;
            if (_byDefinedCode.ContainsKey(item.DefinedCode)) continue;
            _byDefinedCode[item.DefinedCode] = item;
            _extraCount++;
            added++;
        }
        if (added > 0) Interlocked.Exchange(ref _dirty, 1);
        return added;
    }

    public async Task SaveExtraAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_extraCachePath) || _dirty == 0) return;
        var folder = Path.GetDirectoryName(_extraCachePath);
        if (!string.IsNullOrWhiteSpace(folder)) Directory.CreateDirectory(folder);
        var extras = _byDefinedCode.Values
            .Where(x => !_seedCodes.Contains(x.DefinedCode))
            .OrderBy(x => x.DefinedCode, StringComparer.Ordinal)
            .ToList();
        var payload = new MetadataPayload
        {
            GeneratedAt = BeijingClock.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Source = "中国货币网 BondDetailInfo（运行时增量）",
            Records = extras,
        };
        var temp = _extraCachePath + ".tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, payload, JsonOptions, ct);
        }
        File.Move(temp, _extraCachePath, overwrite: true);
        Interlocked.Exchange(ref _dirty, 0);
    }

    private readonly HashSet<string> _seedCodes = new(StringComparer.Ordinal);

    private void LoadEmbeddedSeed()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("bond_meta_seed.json.gz", StringComparison.OrdinalIgnoreCase));
        if (resource is null) throw new InvalidOperationException("内置债券基础资料缺失。");
        using var compressed = assembly.GetManifestResourceStream(resource)!;
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        var payload = JsonSerializer.Deserialize<MetadataPayload>(gzip, JsonOptions);
        if (payload?.Records is null) throw new InvalidOperationException("内置债券基础资料无法读取。");
        foreach (var record in payload.Records)
        {
            if (string.IsNullOrWhiteSpace(record.DefinedCode)) continue;
            _byDefinedCode[record.DefinedCode] = record;
            _seedCodes.Add(record.DefinedCode);
        }
        SeedCount = _byDefinedCode.Count;
    }

    private void LoadExtraCache(string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            using var stream = File.OpenRead(path);
            var payload = JsonSerializer.Deserialize<MetadataPayload>(stream, JsonOptions);
            if (payload?.Records is null) return;
            foreach (var record in payload.Records)
            {
                if (string.IsNullOrWhiteSpace(record.DefinedCode)) continue;
                if (_byDefinedCode.ContainsKey(record.DefinedCode)) continue;
                _byDefinedCode[record.DefinedCode] = record;
                _extraCount++;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A corrupt optional cache must never prevent the app from using the embedded seed.
        }
    }

    private sealed class MetadataPayload
    {
        public string GeneratedAt { get; set; } = "";
        public string Source { get; set; } = "";
        public List<BondMetadata> Records { get; set; } = [];
    }
}
