using System.Text.Json.Serialization;

namespace ForzaX.Core.Models;

public enum NewsKind
{
    Club,
    Press
}

/// <summary>Tek bir haber kaydı. RSS kaynaklarından üretilir ve önbelleğe yazılır.</summary>
public sealed record NewsItem
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Summary { get; init; }
    public required string Url { get; init; }
    public string? ImageUrl { get; init; }
    public required string Source { get; init; }
    public NewsKind Kind { get; init; }
    public string? Category { get; init; }
    public DateTimeOffset PublishedAt { get; init; }

    [JsonIgnore]
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);

    [JsonIgnore]
    public bool HasSummary => !string.IsNullOrWhiteSpace(Summary);

    [JsonIgnore]
    public string KindLabel => Kind == NewsKind.Club ? "Kulüp" : "Basın";

    [JsonIgnore]
    public string SourceInitial =>
        string.IsNullOrWhiteSpace(Source) ? "?" : Source.Trim()[..1].ToUpperInvariant();

    [JsonIgnore]
    public string? SourceIconUrl =>
        Uri.TryCreate(Url, UriKind.Absolute, out var uri)
            ? $"https://www.google.com/s2/favicons?domain={uri.Host}&sz=64"
            : null;

    [JsonIgnore]
    public string CategoryLabel => Category ?? KindLabel;
}
