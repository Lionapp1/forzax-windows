using System.Text.Json.Serialization;

namespace ForzaX.Core.Models;

/// <summary>Kadrodaki bir oyuncu.</summary>
public sealed record Player
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Jersey { get; init; }
    public string Position { get; init; } = "Oyuncu";
    public string PositionGroup { get; init; } = "Diğer";
    public int? Age { get; init; }
    public string? Country { get; init; }
    public string? FlagUrl { get; init; }

    [JsonIgnore]
    public string Initials
    {
        get
        {
            var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            return parts.Length == 1
                ? parts[0][..1].ToUpperInvariant()
                : (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
        }
    }

    [JsonIgnore]
    public string JerseyText => string.IsNullOrWhiteSpace(Jersey) ? "" : $"#{Jersey}";

    [JsonIgnore]
    public string AgeText => Age is null ? "" : $"{Age} yaş";

    [JsonIgnore]
    public string MetaText
    {
        get
        {
            var parts = new[] { Country, AgeText }.Where(p => !string.IsNullOrWhiteSpace(p));
            return string.Join(" · ", parts);
        }
    }
}
