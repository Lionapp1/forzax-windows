using System.Text.Json.Serialization;

namespace ForzaX.Core.Models;

/// <summary>Futbolcu keşfet ekranındaki bir oyuncu: kadro, arama ya da detay kaydı.</summary>
public sealed record PlayerProfile
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Team { get; init; }
    public string? Nationality { get; init; }
    public string? Position { get; init; }
    public string PositionGroup { get; init; } = "Diğer";
    public DateTimeOffset? BirthDate { get; init; }
    public int? Age { get; init; }
    public string? Height { get; init; }
    public string? Weight { get; init; }
    public string? PhotoUrl { get; init; }
    public string? CutoutUrl { get; init; }
    public string? Description { get; init; }
    public string? EspnUrl { get; init; }
    public string? TsdbId { get; init; }
    public string Source { get; init; } = "";
    public string? AlternateName { get; init; }
    public string? BirthPlace { get; init; }
    public string? Gender { get; init; }
    public string? Status { get; init; }
    public string? InstagramUrl { get; init; }
    public string? TwitterUrl { get; init; }
    public string? FacebookUrl { get; init; }
    public string? WebsiteUrl { get; init; }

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
    public string AgeText
    {
        get
        {
            if (Age is not null) return $"{Age} yaş";
            if (BirthDate is null) return "";
            var years = (DateTimeOffset.Now - BirthDate.Value).TotalDays / 365.25;
            return $"{(int)years} yaş";
        }
    }

    [JsonIgnore]
    public string BirthDateText =>
        BirthDate is null ? "" : BirthDate.Value.ToLocalTime().ToString("d MMMM yyyy", Text.TurkishText.Culture);

    [JsonIgnore]
    public string MetaText
    {
        get
        {
            var parts = new[] { Team, Nationality }.Where(p => !string.IsNullOrWhiteSpace(p));
            return string.Join(" · ", parts);
        }
    }

    [JsonIgnore]
    public string PositionText => string.IsNullOrWhiteSpace(Position) ? PositionGroup : Position;

    [JsonIgnore]
    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoUrl);

    [JsonIgnore]
    public string DetailPhotoUrl =>
        !string.IsNullOrWhiteSpace(CutoutUrl) ? CutoutUrl! : PhotoUrl ?? "";

    [JsonIgnore]
    public bool HasSocials =>
        !string.IsNullOrWhiteSpace(InstagramUrl)
        || !string.IsNullOrWhiteSpace(TwitterUrl)
        || !string.IsNullOrWhiteSpace(FacebookUrl)
        || !string.IsNullOrWhiteSpace(WebsiteUrl);
}
