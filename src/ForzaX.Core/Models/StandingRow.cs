using System.Text.Json.Serialization;

namespace ForzaX.Core.Models;

/// <summary>Puan durumundaki bir takım satırı.</summary>
public sealed record StandingRow(
    int Rank,
    string Team,
    string? Badge,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    int Points)
{
    [JsonIgnore]
    public bool IsGalatasaray =>
        Team.Contains("Galatasaray", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public int GoalDifference => GoalsFor - GoalsAgainst;

    [JsonIgnore]
    public string GoalDifferenceText => GoalDifference > 0 ? $"+{GoalDifference}" : GoalDifference.ToString();
}
