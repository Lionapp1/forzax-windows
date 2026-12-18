using System.Text.Json.Serialization;

namespace ForzaX.Core.Models;

public enum ArticleBlockKind
{
    Paragraph,
    Heading,
    Quote
}

public sealed record ArticleBlock(ArticleBlockKind Kind, string Text);

/// <summary>Bir haber sayfasından çıkarılan tam okunabilir içerik.</summary>
public sealed record ArticleContent
{
    public required string Url { get; init; }
    public required string Title { get; init; }
    public string? ImageUrl { get; init; }
    public IReadOnlyList<ArticleBlock> Blocks { get; init; } = Array.Empty<ArticleBlock>();
    public DateTimeOffset FetchedAt { get; init; } = DateTimeOffset.Now;
    public string? Error { get; init; }

    [JsonIgnore]
    public bool HasContent => Blocks.Count > 0;
}
