using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using ForzaX.Core.Models;
using ForzaX.Core.Text;

namespace ForzaX.Core.Services;

/// <summary>
/// Haber sayfasını indirir, reklam/menü gürültüsünü temizler ve okunabilir
/// başlık/paragraf blokları çıkarır. Sonuç önbelleğe alınır.
/// </summary>
public sealed class ArticleReaderService
{
    private const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private const int MaxBlocks = 80;

    private static readonly string[] Boilerplate =
    {
        "çerez", "cookie", "abonelik", "abone ol", "bülten", "reklam", "advertisement",
        "tüm hakları", "copyright", "bizi takip", "sosyal medya", "yorum yap", "yorumlar",
        "ilgili haber", "diğer haber", "devamını oku", "haberin devamı", "kanalına abone",
        "whatsapp", "telegram", "indirmek için", "bildirimleri", "kişisel veriler"
    };

    private static readonly string[] BadContainerHints =
    {
        "related", "recommend", "sidebar", "widget", "advert", "reklam", "comment",
        "yorum", "share", "newsletter", "footer", "header", "menu"
    };

    private readonly HttpClient _http;
    private readonly string _cacheDir;

    public ArticleReaderService(HttpClient http, string cacheDir)
    {
        _http = http;
        _cacheDir = Path.Combine(cacheDir, "articles");
        Directory.CreateDirectory(_cacheDir);
    }

    public async Task<ArticleContent> GetArticleAsync(
        string url,
        string fallbackTitle,
        bool force = false,
        CancellationToken ct = default)
    {
        var cachePath = Path.Combine(_cacheDir, CacheKey(url) + ".json");

        if (!force)
        {
            var cached = await JsonFile.ReadAsync<ArticleContent>(cachePath, ct);
            if (cached is not null) return cached;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd(UserAgent);
            request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
            request.Headers.AcceptLanguage.ParseAdd("tr-TR,tr;q=0.9,en;q=0.7");

            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);
            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync(ct);
            var finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url;

            // Çok büyük sayfalarda bellek/UI takılmasını önle.
            if (html.Length > 4_000_000) html = html[..4_000_000];

            var article = await Task.Run(() => Extract(finalUrl, html, fallbackTitle), ct);

            if (article.HasContent)
                await JsonFile.WriteAsync(cachePath, article, ct);

            return article;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return new ArticleContent
            {
                Url = url,
                Title = fallbackTitle,
                Error = "Haber içeriği alınamadı."
            };
        }
    }

    /// <summary>HTML'den okunabilir içerik çıkarır. Ağ erişimi gerektirmez; test edilebilir.</summary>
    public static ArticleContent Extract(string url, string html, string fallbackTitle)
    {
        var parser = new HtmlParser();
        var doc = parser.ParseDocument(html);
        var baseUri = Uri.TryCreate(url, UriKind.Absolute, out var parsed) ? parsed : null;

        var h1 = CleanText(doc.QuerySelector("h1")?.TextContent);
        var title = MetaContent(doc, "og:title")
                    ?? (string.IsNullOrWhiteSpace(h1) ? fallbackTitle : h1);
        if (string.IsNullOrWhiteSpace(title)) title = fallbackTitle;

        var image = ResolveUrl(baseUri,
            MetaContent(doc, "og:image") ?? MetaContent(doc, "twitter:image"));

        foreach (var element in doc.QuerySelectorAll(
                     "script,style,noscript,nav,header,footer,aside,form,iframe,svg,button,figcaption").ToList())
            element.Remove();

        var best = FindBestContainer(doc);
        var blocks = best is null ? new List<ArticleBlock>() : ExtractBlocks(best);

        if (blocks.Count == 0 && best is not null && best.LocalName != "body")
            blocks = ExtractBlocks(doc.Body!);

        // Sayfa başlığı ilk paragraf olarak tekrar etmesin.
        if (blocks.Count > 0 && TitleKey(blocks[0].Text) == TitleKey(title))
            blocks.RemoveAt(0);

        return new ArticleContent
        {
            Url = url,
            Title = title,
            ImageUrl = image,
            Blocks = blocks,
            Error = blocks.Count == 0 ? "Okunabilir içerik bulunamadı." : null
        };
    }

    private static IElement? FindBestContainer(IDocument doc)
    {
        var candidates = new List<(IElement Element, int Bonus)>();

        void Add(string selector, int bonus)
        {
            foreach (var element in doc.QuerySelectorAll(selector))
                candidates.Add((element, bonus));
        }

        Add("article", 1000);
        Add("[itemprop='articleBody']", 900);
        Add("main", 600);
        Add(".article-content", 500);
        Add(".article-body", 500);
        Add(".news-content", 400);
        Add(".detail-content", 400);
        Add(".content", 200);
        Add("#content", 200);

        if (doc.Body is not null) candidates.Add((doc.Body, 0));

        IElement? best = null;
        var bestScore = 0;
        foreach (var (element, bonus) in candidates)
        {
            var textLength = element.QuerySelectorAll("p").Sum(p => CleanText(p.TextContent).Length);
            var score = textLength + bonus;
            if (score > bestScore)
            {
                bestScore = score;
                best = element;
            }
        }

        return best;
    }

    private static List<ArticleBlock> ExtractBlocks(IElement container)
    {
        var blocks = new List<ArticleBlock>();

        foreach (var node in container.QuerySelectorAll("h2,h3,p,blockquote"))
        {
            if (node.Ancestors<IElement>().Any(IsBadContainer)) continue;

            var text = CleanText(node.TextContent);
            var kind = node.LocalName switch
            {
                "h2" or "h3" => ArticleBlockKind.Heading,
                "blockquote" => ArticleBlockKind.Quote,
                _ => ArticleBlockKind.Paragraph
            };

            var minimum = kind == ArticleBlockKind.Heading ? 3 : 40;
            if (text.Length < minimum) continue;
            if (IsBoilerplate(text) || IsCaption(text)) continue;
            if (blocks.Count > 0 && blocks[^1].Text == text) continue;
            if (blocks.Count > 0 && blocks[^1].Text.Contains(text, StringComparison.Ordinal) && text.Length < 80) continue;

            blocks.Add(new ArticleBlock(kind, text));
            if (blocks.Count >= MaxBlocks) break;
        }

        // Paragraf etiketi kullanmayan siteler için: sadece metin içeren div'leri topla.
        if (blocks.Count < 3)
        {
            foreach (var div in container.QuerySelectorAll("div"))
            {
                if (blocks.Count >= MaxBlocks) break;
                if (div.Children.Any(c => c.LocalName is "p" or "div" or "article" or "section" or "ul" or "ol"))
                    continue;
                if (div.Ancestors<IElement>().Any(IsBadContainer)) continue;

                var text = CleanText(div.TextContent);
                if (text.Length < 80 || IsBoilerplate(text) || IsCaption(text)) continue;
                if (blocks.Any(b => b.Text == text || b.Text.Contains(text, StringComparison.Ordinal))) continue;

                blocks.Add(new ArticleBlock(ArticleBlockKind.Paragraph, text));
            }
        }

        return blocks;
    }

    private static bool IsCaption(string text)
    {
        var lower = TurkishText.Lower(text);
        if (lower.Length <= 3) return true;
        return lower.StartsWith("fotoğraf:")
               || lower.StartsWith("foto:")
               || lower.StartsWith("görsel:")
               || lower.StartsWith("aa)")
               || lower.StartsWith("(aa")
               || lower.StartsWith("dha)")
               || lower.StartsWith("iha)")
               || lower is "aa" or "dha" or "iha" or "reklam";
    }

    private static string TitleKey(string text)
    {
        var lower = TurkishText.Lower(text);
        var chars = lower.Where(char.IsLetterOrDigit).ToArray();
        return new string(chars);
    }

    private static bool IsBadContainer(IElement element)
    {
        var classes = (element.ClassName ?? "").ToLowerInvariant();
        var id = (element.Id ?? "").ToLowerInvariant();
        var label = classes + " " + id;
        return BadContainerHints.Any(label.Contains);
    }

    private static bool IsBoilerplate(string text)
    {
        var lower = TurkishText.Lower(text);
        return Boilerplate.Any(lower.Contains);
    }

    private static string CleanText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var text = WebUtility.HtmlDecode(raw)
            .Replace('\u00A0', ' ')
            .Replace("\u200B", "");
        return Regex.Replace(text, "\\s+", " ").Trim();
    }

    private static string? MetaContent(IDocument doc, string property)
    {
        var element = doc.QuerySelector($"meta[property='{property}'], meta[name='{property}']");
        var content = element?.GetAttribute("content");
        return string.IsNullOrWhiteSpace(content) ? null : content.Trim();
    }

    private static string? ResolveUrl(Uri? baseUri, string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (Uri.TryCreate(raw, UriKind.Absolute, out var absolute) && absolute.Scheme is "http" or "https")
            return absolute.ToString();
        if (baseUri is null) return null;
        return Uri.TryCreate(baseUri, raw, out var combined) && combined.Scheme is "http" or "https"
            ? combined.ToString()
            : null;
    }

    private static string CacheKey(string url) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)))[..32].ToLowerInvariant();
}
