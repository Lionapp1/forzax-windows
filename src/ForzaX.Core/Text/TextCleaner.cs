using System.Net;
using System.Text.RegularExpressions;

namespace ForzaX.Core.Text;

/// <summary>RSS içeriklerindeki HTML parçalarını okunabilir düz metne çevirir.</summary>
public static partial class TextCleaner
{
    [GeneratedRegex("<[^>]+>", RegexOptions.Singleline)]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"</(p|div|li|h[1-6]|tr)>|<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockBreakRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();

    [GeneratedRegex(@"<img[^>]+src=[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ImgRegex();

    public static string? CleanHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;

        var text = BlockBreakRegex().Replace(html, " ");
        text = TagRegex().Replace(text, " ");
        text = WebUtility.HtmlDecode(text);
        text = SpaceRegex().Replace(text, " ").Trim();

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    public static string? FirstImageUrl(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var match = ImgRegex().Match(html);
        return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
    }

    public static string? Shorten(string? text, int maxLength = 300)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var trimmed = text.Trim();
        if (trimmed.Length <= maxLength) return trimmed;

        var cut = trimmed.LastIndexOf(' ', maxLength);
        if (cut < maxLength / 2) cut = maxLength;

        return trimmed[..cut].TrimEnd(' ', ',', '.', ';', ':') + "…";
    }
}
