using System.Text.Json;
using ForzaX.Core.Models;
using ForzaX.Core.Text;

namespace ForzaX.Core.Services;

/// <summary>
/// Haber akışından konu kümeleri çıkarıp "forzaX Özel" editoryal özeti üretir.
/// Özet iki saatte bir yenilenir ve diske önbelleklenir.
/// </summary>
public sealed class EditorialService
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(2);

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "bir", "icin", "ile", "ve", "bu", "da", "de", "son", "yeni", "haber", "haberi",
        "olarak", "olan", "gibi", "daha", "cok", "en", "mac", "saat", "bugun", "dun",
        "aciklama", "aciklandi", "iddia", "iddiaya", "gore", "var", "yok", "ama", "ancak",
        "kadar", "sonra", "once", "iste", "flas", "son", "dakika", "ozel", "galatasaray"
    };

    private readonly string _cachePath;
    private EditorialDigest? _current;
    private bool _loaded;

    public EditorialService(string cacheDir)
    {
        _cachePath = Path.Combine(cacheDir, "ozel-cache.json");
    }

    /// <summary>İki saatten eski değilse mevcut özeti döndürür, değilse yeniden üretir.</summary>
    public EditorialDigest? GetDigest(IReadOnlyList<NewsItem> news, DateTimeOffset now, bool force = false)
    {
        if (!_loaded)
        {
            _current = ReadCache();
            _loaded = true;
        }

        if (!force && _current is not null && now - _current.GeneratedAt < RefreshInterval)
            return _current;

        var digest = Build(news, now);
        if (digest is not null)
        {
            _current = digest;
            WriteCache(digest);
        }

        return _current;
    }

    /// <summary>Diske yazılmış son özeti döndürür (haber verisi gerektirmez).</summary>
    public EditorialDigest? GetCachedDigest()
    {
        if (!_loaded)
        {
            _current = ReadCache();
            _loaded = true;
        }
        return _current;
    }

    public static EditorialDigest? Build(IReadOnlyList<NewsItem> news, DateTimeOffset now)
    {
        if (news.Count == 0) return null;

        // Son 4 günün haberleri; azsa tüm akış.
        var candidates = news.Where(n => now - n.PublishedAt < TimeSpan.FromDays(4)).ToList();
        if (candidates.Count < 3) candidates = news.ToList();

        var tokenSets = candidates.ToDictionary(n => n, n => Tokens(n.Title));
        var documentFrequency = tokenSets.Values
            .SelectMany(t => t)
            .GroupBy(t => t)
            .ToDictionary(g => g.Key, g => g.Count());

        // Neredeyse her haberde geçen kelimeler konu ayırt etmez.
        var maxDf = Math.Max(3, (int)(candidates.Count * 0.20));
        var distinctive = tokenSets.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Where(t => documentFrequency[t] <= maxDf).ToHashSet());

        var clusters = BuildClusters(candidates, distinctive);
        var entries = clusters
            .OrderByDescending(c => c.Items.Count)
            .ThenByDescending(c => c.Newest)
            .Take(6)
            .Select(ToEntry)
            .Where(e => e is not null)
            .Select(e => e!)
            .ToList();

        if (entries.Count == 0) return null;

        var sources = entries
            .SelectMany(e => e.Sources.Split(", ", StringSplitOptions.RemoveEmptyEntries))
            .Distinct()
            .ToList();

        var title = entries[0].Title;
        if (title.Length > 72) title = title[..71].TrimEnd() + "…";

        return new EditorialDigest
        {
            Id = $"ozel-{now:yyyyMMdd-HH}",
            Title = title,
            Intro = $"{entries.Count} gelişme, {sources.Count} kaynak. Son saatlerin öne çıkanları, kaynaklardaki bilgiler ışığında forzaX editör masasında derlendi.",
            Entries = entries,
            Sources = sources,
            GeneratedAt = now
        };
    }

    private static List<Cluster> BuildClusters(
        List<NewsItem> items, Dictionary<NewsItem, HashSet<string>> tokens)
    {
        var clusters = new List<Cluster>();

        foreach (var item in items.OrderByDescending(i => i.PublishedAt))
        {
            var itemTokens = tokens[item];
            var cluster = clusters.FirstOrDefault(c =>
                c.Items.Any(other => Similar(tokens[other], itemTokens)));

            if (cluster is null)
            {
                cluster = new Cluster();
                clusters.Add(cluster);
            }

            cluster.Items.Add(item);
        }

        return clusters;
    }

    private static bool Similar(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0) return false;
        var shared = a.Count(b.Contains);
        var smallest = Math.Min(a.Count, b.Count);
        return shared >= 2 && shared >= smallest * 0.6;
    }

    private static HashSet<string> Tokens(string title)
    {
        var tokens = new HashSet<string>(StringComparer.Ordinal);

        foreach (var raw in TurkishText.Lower(title)
                     .Split(new[] { ' ', '\'', '"', '“', '”', '‘', '’', ',', '.', ':', ';', '!', '?', '-', '–', '—', '(', ')', '[', ']', '/', '|' },
                         StringSplitOptions.RemoveEmptyEntries))
        {
            var token = new string(raw.Where(char.IsLetterOrDigit).ToArray());
            if (token.Length < 4) continue;
            if (StopWords.Contains(token)) continue;
            if (token.Length > 6) token = token[..6];
            tokens.Add(token);
        }

        return tokens;
    }

    private static EditorialEntry? ToEntry(Cluster cluster)
    {
        var best = cluster.Items
            .OrderByDescending(i => i.Kind == NewsKind.Club)
            .ThenByDescending(i => i.HasImage)
            .ThenByDescending(i => i.PublishedAt)
            .First();

        var bestKey = TitleKey(best.Title);
        var summary = cluster.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.Summary))
            .OrderByDescending(i => i.HasImage)
            .Select(i => i.Summary!)
            .FirstOrDefault(s => TitleKey(s) != bestKey) ?? best.Summary;

        var sources = cluster.Items
            .Select(i => i.Source)
            .Distinct()
            .Take(4)
            .ToList();

        return new EditorialEntry
        {
            Title = best.Title,
            Summary = TextCleaner.Shorten(summary, 220),
            Sources = string.Join(", ", sources),
            Url = best.Url,
            PublishedAt = best.PublishedAt
        };
    }

    private static string TitleKey(string text)
    {
        var lower = TurkishText.Lower(text);
        return new string(lower.Where(char.IsLetterOrDigit).ToArray());
    }

    private EditorialDigest? ReadCache()
    {
        try
        {
            if (!File.Exists(_cachePath)) return null;
            return JsonSerializer.Deserialize<EditorialDigest>(
                File.ReadAllText(_cachePath), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void WriteCache(EditorialDigest digest)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
            File.WriteAllText(_cachePath,
                JsonSerializer.Serialize(digest, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed class Cluster
    {
        public List<NewsItem> Items { get; } = new();
        public DateTimeOffset Newest => Items.Count == 0 ? DateTimeOffset.MinValue : Items.Max(i => i.PublishedAt);
    }
}
