using System.Text.Json.Serialization;

namespace ForzaX.Core.Models;

/// <summary>Bir maç: yaklaşan fikstür ya da oynanmış sonuç.</summary>
public sealed record Fixture
{
    public required string Id { get; init; }
    public required string League { get; init; }
    public DateTimeOffset Kickoff { get; init; }
    public required string HomeTeam { get; init; }
    public required string AwayTeam { get; init; }
    public string? HomeBadge { get; init; }
    public string? AwayBadge { get; init; }
    public int? HomeScore { get; init; }
    public int? AwayScore { get; init; }
    public string? Venue { get; init; }
    public bool IsFinished { get; init; }

    [JsonIgnore]
    public bool HasScore => HomeScore.HasValue && AwayScore.HasValue;

    [JsonIgnore]
    public string ScoreText => HasScore ? $"{HomeScore} - {AwayScore}" : "—";

    [JsonIgnore]
    public bool IsGalatasarayHome =>
        HomeTeam.Contains("Galatasaray", StringComparison.OrdinalIgnoreCase);

    /// <summary>Galatasaray açısından sonuç harfi: G, B ya da M.</summary>
    [JsonIgnore]
    public string ResultLetter
    {
        get
        {
            if (!HasScore) return string.Empty;
            var gs = IsGalatasarayHome ? HomeScore!.Value : AwayScore!.Value;
            var other = IsGalatasarayHome ? AwayScore!.Value : HomeScore!.Value;
            return gs > other ? "G" : gs == other ? "B" : "M";
        }
    }

    /// <summary>Galatasaray açısından uzun sonuç metni.</summary>
    [JsonIgnore]
    public string ResultLabel => ResultLetter switch
    {
        "G" => "Galibiyet",
        "B" => "Beraberlik",
        "M" => "Mağlubiyet",
        _ => string.Empty
    };

    [JsonIgnore]
    public int? GalatasarayScore =>
        HasScore ? (IsGalatasarayHome ? HomeScore : AwayScore) : null;

    [JsonIgnore]
    public int? OpponentScore =>
        HasScore ? (IsGalatasarayHome ? AwayScore : HomeScore) : null;
}
