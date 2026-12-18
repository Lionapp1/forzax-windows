using System.Text;
using System.Text.Json.Serialization;
using ForzaX.Core.Text;

namespace ForzaX.Core.Models;

/// <summary>"forzaX Özel" derlemesindeki tek bir gelişme.</summary>
public sealed record EditorialEntry
{
    public required string Title { get; init; }
    public string? Summary { get; init; }
    public required string Sources { get; init; }
    public required string Url { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
}

/// <summary>Kaynaklardan otomatik üretilen, iki saatte bir yenilenen editoryal özet.</summary>
public sealed record EditorialDigest
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Intro { get; init; }
    public IReadOnlyList<EditorialEntry> Entries { get; init; } = Array.Empty<EditorialEntry>();
    public IReadOnlyList<string> Sources { get; init; } = Array.Empty<string>();
    public DateTimeOffset GeneratedAt { get; init; }

    [JsonIgnore]
    public bool HasEntries => Entries.Count > 0;

    [JsonIgnore]
    public string GeneratedAtText =>
        GeneratedAt.ToLocalTime().ToString("d MMMM HH:mm", TurkishText.Culture);

    [JsonIgnore]
    public string PlainText
    {
        get
        {
            var builder = new StringBuilder();
            builder.AppendLine("forzaX ÖZEL");
            builder.AppendLine(GeneratedAtText);
            builder.AppendLine();
            builder.AppendLine(Title);
            builder.AppendLine(Intro);
            builder.AppendLine();

            for (var i = 0; i < Entries.Count; i++)
            {
                var entry = Entries[i];
                builder.AppendLine($"{i + 1}. {entry.Title}");
                if (!string.IsNullOrWhiteSpace(entry.Summary)) builder.AppendLine(entry.Summary);
                builder.AppendLine($"Kaynak: {entry.Sources}");
                builder.AppendLine();
            }

            builder.AppendLine("forzaX · github.com/Lionapp1/forzax-windows");
            return builder.ToString();
        }
    }
}
