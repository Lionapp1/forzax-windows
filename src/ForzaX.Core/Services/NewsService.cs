using System.Text;
using ForzaX.Core.Feeds;
using ForzaX.Core.Models;
using ForzaX.Core.Text;

namespace ForzaX.Core.Services;

/// <summary>Haber kaynağı tanımı.</summary>
public sealed record NewsSource(
    string Name,
    string Url,
    bool IsOfficial = false,
    bool FilterGalatasaray = false,
    bool UseSummary = true);

/// <summary>Haber yükleme sonucu. Ağ yoksa önbellekten döner.</summary>
public sealed record NewsResult(
    IReadOnlyList<NewsItem> Items,
    DateTimeOffset UpdatedAt,
    bool FromCache,
    IReadOnlyList<string> Errors);

/// <summary>
/// Galatasaray haberlerini birden çok RSS kaynağından toplar, Galatasaray ile
/// ilgili olanları süzer, tekrarları temizler ve önbelleğe yazar.
/// </summary>
public sealed class NewsService
{
    public const int MaxItems = 200;

    public static IReadOnlyList<NewsSource> DefaultSources { get; } = new NewsSource[]
    {
        new("Galatasaray.org", "https://www.galatasaray.org/xml/gs.rss", IsOfficial: true),
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/spor", FilterGalatasaray: true),
        new("Habertürk", "https://www.haberturk.com/rss/spor.xml", FilterGalatasaray: true),
        new("Sabah", "https://www.sabah.com.tr/rss/spor.xml", FilterGalatasaray: true),
        new("Ajansspor", "https://www.ajansspor.com/rss", FilterGalatasaray: true),
        new("Fotomaç", "https://www.fotomac.com.tr/rss/galatasaray.xml")
    };

    /// <summary>Tek bir kaynağın akışı ele geçirmemesi için kaynak başına üst sınır.</summary>
    public const int MaxItemsPerSource = 40;

    private static readonly string[] GalatasarayKeywords =
    {
        "galatasaray", "cimbom", "cim-bom", "cim bom", "sarı-kırmızı", "sarı kırmızı", "aslan"
    };

    private readonly HttpClient _http;
    private readonly string _cacheDir;
    private readonly IReadOnlyList<NewsSource> _sources;
    private readonly string _cachePath;

    public NewsService(HttpClient http, string cacheDir, IEnumerable<NewsSource>? sources = null)
    {
        _http = http;
        _cacheDir = cacheDir;
        _sources = (sources ?? DefaultSources).ToList();
        _cachePath = Path.Combine(cacheDir, "news-cache.json");
    }

    public async Task<NewsResult> GetNewsAsync(bool force = false, CancellationToken ct = default)
    {
        _ = force; // Şimdilik her çağrı tazedir; imza, gelecekte TTL eklenebilsin diye var.

        var fetches = await Task.WhenAll(_sources.Select(s => FetchAsync(s, ct)));
        var errors = fetches.Where(f => f.Error is not null)
            .Select(f => $"{f.Source.Name}: {f.Error}")
            .ToList();

        var items = fetches.SelectMany(MapItems)
            // Ne özeti ne görseli olan boş haberleri akışa koyma.
            .Where(i => i.Kind == NewsKind.Club || i.HasImage || i.HasSummary)
            .ToList();

        if (items.Count == 0)
        {
            var cached = await JsonFile.ReadAsync<NewsCache>(_cachePath, ct);
            if (cached is not null)
                return new NewsResult(cached.Items, cached.UpdatedAt, true, errors);

            errors.Add("Haber kaynaklarına ulaşılamadı.");
            return new NewsResult(Array.Empty<NewsItem>(), DateTimeOffset.MinValue, false, errors);
        }

        var merged = Merge(items);
        var updatedAt = DateTimeOffset.Now;
        await JsonFile.WriteAsync(_cachePath, new NewsCache(updatedAt, merged), ct);

        return new NewsResult(merged, updatedAt, false, errors);
    }

    private async Task<SourceResult> FetchAsync(NewsSource source, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync(source.Url, HttpCompletionOption.ResponseContentRead, ct);
            response.EnsureSuccessStatusCode();
            var xml = await response.Content.ReadAsStringAsync(ct);
            var entries = FeedParser.Parse(xml, new Uri(source.Url));
            return new SourceResult(source, entries, null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new SourceResult(source, Array.Empty<FeedEntry>(), ex.Message);
        }
    }

    private static IEnumerable<NewsItem> MapItems(SourceResult result)
    {
        foreach (var entry in result.Entries)
        {
            var title = CleanTitle(entry.Title, entry.SourceName);
            if (string.IsNullOrWhiteSpace(title)) continue;
            if (result.Source.FilterGalatasaray && !IsGalatasarayRelated(title)) continue;

            var summary = result.Source.UseSummary ? entry.Summary : null;
            if (summary is not null && IsRedundant(summary, title)) summary = null;

            yield return new NewsItem
            {
                Id = entry.Link,
                Title = title,
                Summary = summary,
                Url = entry.Link,
                ImageUrl = entry.ImageUrl,
                Source = result.Source.IsOfficial ? "Galatasaray.org" : entry.SourceName ?? result.Source.Name,
                Kind = result.Source.IsOfficial ? NewsKind.Club : NewsKind.Press,
                Category = result.Source.IsOfficial ? CategoryFromUrl(entry.Link) : null,
                PublishedAt = entry.PublishedAt ?? DateTimeOffset.Now
            };
        }
    }

    /// <summary>Resmî haber önce, görselli haber önce, sonra en yeni olacak şekilde tekilleştirir.</summary>
    private static IReadOnlyList<NewsItem> Merge(List<NewsItem> items)
    {
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var merged = new List<NewsItem>();

        // Kaynak başına sınır: tek bir besleme tüm akışı doldurmasın.
        var capped = items
            .GroupBy(i => i.Source)
            .SelectMany(g => g.OrderByDescending(i => i.PublishedAt).Take(MaxItemsPerSource))
            .ToList();

        foreach (var item in capped
                     .OrderByDescending(i => i.Kind == NewsKind.Club)
                     .ThenByDescending(i => i.HasImage)
                     .ThenByDescending(i => i.PublishedAt))
        {
            if (!seenUrls.Add(item.Url)) continue;
            merged.Add(item);
        }

        return merged
            .GroupBy(i => TitleKey(i.Title))
            .Select(g => g.First())
            .OrderByDescending(i => i.PublishedAt)
            .Take(MaxItems)
            .ToList();
    }

    private static string CleanTitle(string title, string? sourceName)
    {
        var cleaned = title.Trim();
        if (string.IsNullOrWhiteSpace(sourceName)) return cleaned;

        foreach (var dash in new[] { " - ", " – ", " | " })
        {
            var suffix = dash + sourceName.Trim();
            if (cleaned.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                return cleaned[..^suffix.Length].Trim();
        }

        return cleaned;
    }

    private static bool IsGalatasarayRelated(string title) =>
        GalatasarayKeywords.Any(keyword => TurkishText.ContainsIgnoreCase(title, keyword));

    private static bool IsRedundant(string summary, string title)
    {
        var key = TitleKey(title);
        var summaryKey = TitleKey(summary);
        return summaryKey.Contains(key, StringComparison.Ordinal) && key.Length > 12;
    }

    private static string TitleKey(string title)
    {
        var lower = TurkishText.Lower(title);
        var builder = new StringBuilder(lower.Length);
        foreach (var ch in lower)
        {
            if (char.IsLetterOrDigit(ch)) builder.Append(ch);
        }
        return builder.ToString();
    }

    private static string? CategoryFromUrl(string url)
    {
        var marker = "/haber/";
        var index = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0) return null;

        var rest = url[(index + marker.Length)..];
        var segment = rest.Split('/', '?', '#')[0].ToLowerInvariant();

        return segment switch
        {
            "futbol" => "Futbol",
            "basketbol" => "Basketbol",
            "voleybol" => "Voleybol",
            _ => "Kulüp"
        };
    }

    private sealed record SourceResult(NewsSource Source, IReadOnlyList<FeedEntry> Entries, string? Error);
}
