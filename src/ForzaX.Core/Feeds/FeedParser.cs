using System.Globalization;
using System.Xml.Linq;
using ForzaX.Core.Text;

namespace ForzaX.Core.Feeds;

/// <summary>Bir RSS/Atom öğesinden çıkarılan ham alanlar.</summary>
public sealed record FeedEntry
{
    public required string Title { get; init; }
    public required string Link { get; init; }
    public string? Summary { get; init; }
    public string? ImageUrl { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public string? SourceName { get; init; }
}

/// <summary>
/// Bağımlılıksız RSS 2.0 ve Atom ayrıştırıcısı. Görselleri enclosure,
/// media:content/thumbnail, &lt;image&gt;&lt;url&gt; ve içerikteki &lt;img&gt; etiketlerinden bulur.
/// </summary>
public static class FeedParser
{
    public static IReadOnlyList<FeedEntry> Parse(string xml, Uri baseUri)
    {
        if (string.IsNullOrWhiteSpace(xml)) return Array.Empty<FeedEntry>();

        var doc = XDocument.Parse(xml, LoadOptions.None);
        var root = doc.Root;
        if (root is null) return Array.Empty<FeedEntry>();

        var isAtom = root.Name.LocalName.Equals("feed", StringComparison.OrdinalIgnoreCase);
        var itemName = isAtom ? "entry" : "item";

        var items = root.Descendants()
            .Where(e => e.Name.LocalName.Equals(itemName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var entries = new List<FeedEntry>(items.Count);
        foreach (var item in items)
        {
            var title = TextCleaner.CleanHtml(DirectText(item, "title"));
            var link = FindLink(item, isAtom, baseUri);
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link)) continue;

            var rawSummary = DirectText(item, isAtom ? "summary" : "description")
                             ?? FirstDescendantText(item, "encoded")
                             ?? DirectText(item, "content");

            var summary = TextCleaner.Shorten(TextCleaner.CleanHtml(rawSummary));
            var image = FindImage(item, baseUri, rawSummary);
            var published = ParseDate(
                DirectText(item, "pubDate")
                ?? DirectText(item, "published")
                ?? DirectText(item, "updated")
                ?? FirstDescendantText(item, "date"));

            var sourceName = DirectText(item, "source");

            entries.Add(new FeedEntry
            {
                Title = title,
                Link = link,
                Summary = summary,
                ImageUrl = image,
                PublishedAt = published,
                SourceName = string.IsNullOrWhiteSpace(sourceName) ? null : sourceName.Trim()
            });
        }

        return entries;
    }

    private static string? DirectText(XElement parent, string localName) =>
        parent.Elements()
            .FirstOrDefault(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private static string? FirstDescendantText(XElement parent, string localName) =>
        parent.Descendants()
            .FirstOrDefault(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private static string? FindLink(XElement item, bool isAtom, Uri baseUri)
    {
        string? raw;
        if (isAtom)
        {
            var link = item.Elements()
                .FirstOrDefault(e => e.Name.LocalName.Equals("link", StringComparison.OrdinalIgnoreCase)
                                     && (e.Attribute("rel")?.Value is null or "alternate"));
            raw = link?.Attribute("href")?.Value;
        }
        else
        {
            raw = DirectText(item, "link")
                  ?? item.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("link", StringComparison.OrdinalIgnoreCase))
                      ?.Attribute("href")?.Value;
        }

        return ResolveUrl(raw, baseUri);
    }

    private static string? FindImage(XElement item, Uri baseUri, string? rawSummary)
    {
        foreach (var element in item.Descendants())
        {
            var local = element.Name.LocalName;
            if (local.Equals("enclosure", StringComparison.OrdinalIgnoreCase)
                || local.Equals("content", StringComparison.OrdinalIgnoreCase)
                || local.Equals("thumbnail", StringComparison.OrdinalIgnoreCase))
            {
                var url = element.Attribute("url")?.Value;
                var type = element.Attribute("type")?.Value;
                if (string.IsNullOrWhiteSpace(url)) continue;
                if (type is not null && !type.StartsWith("image", StringComparison.OrdinalIgnoreCase)) continue;
                if (IsImageUrl(url)) return ResolveUrl(url, baseUri);
            }
            else if (local.Equals("image", StringComparison.OrdinalIgnoreCase))
            {
                var url = element.Elements()
                              .FirstOrDefault(e => e.Name.LocalName.Equals("url", StringComparison.OrdinalIgnoreCase))
                              ?.Value
                          ?? element.Attribute("href")?.Value;
                if (!string.IsNullOrWhiteSpace(url)) return ResolveUrl(url, baseUri);
            }
        }

        return ResolveUrl(TextCleaner.FirstImageUrl(rawSummary), baseUri);
    }

    private static bool IsImageUrl(string url)
    {
        var path = url.Split('?', '#')[0];
        return path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)
               || url.Contains("/image", StringComparison.OrdinalIgnoreCase)
               || url.Contains("img", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ResolveUrl(string? raw, Uri baseUri)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        raw = raw.Trim();
        if (raw.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return null;

        if (Uri.TryCreate(raw, UriKind.Absolute, out var absolute)
            && absolute.Scheme is "http" or "https")
            return absolute.ToString();

        return Uri.TryCreate(baseUri, raw, out var combined) && combined.Scheme is "http" or "https"
            ? combined.ToString()
            : null;
    }

    private static DateTimeOffset? ParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw.Trim(), CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out var value)
            ? value
            : null;
    }
}
