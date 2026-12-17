using System.Globalization;
using System.Text.Json;
using ForzaX.Core.Models;

namespace ForzaX.Core.Services;

/// <summary>Puan durumu yükleme sonucu.</summary>
public sealed record StandingsResult(
    IReadOnlyList<StandingRow> Rows,
    string SeasonLabel,
    DateTimeOffset UpdatedAt,
    bool FromCache,
    string? Error);

/// <summary>Süper Lig puan durumunu ESPN'in herkese açık verisinden getirir.</summary>
public sealed class StandingsService
{
    private const string UrlTemplate =
        "https://site.api.espn.com/apis/v2/sports/soccer/tur.1/standings?season={0}";

    private readonly HttpClient _http;
    private readonly string _cachePath;

    public StandingsService(HttpClient http, string cacheDir)
    {
        _http = http;
        _cachePath = Path.Combine(cacheDir, "standings-cache.json");
    }

    /// <summary>Avrupa futbol sezonu ağustosta başlar; sezon yılı başlangıç yılıdır.</summary>
    public static int CurrentSeasonYear(DateTimeOffset now) => now.Month >= 7 ? now.Year : now.Year - 1;

    public async Task<StandingsResult> GetStandingsAsync(bool force = false, CancellationToken ct = default)
    {
        _ = force;

        try
        {
            var url = string.Format(CultureInfo.InvariantCulture, UrlTemplate, CurrentSeasonYear(DateTimeOffset.Now));
            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            var (rows, seasonLabel) = Parse(json);

            if (rows.Count == 0)
                throw new InvalidOperationException("Puan durumu boş döndü.");

            var updatedAt = DateTimeOffset.Now;
            await JsonFile.WriteAsync(_cachePath, new StandingsCache(updatedAt, seasonLabel, rows), ct);
            return new StandingsResult(rows, seasonLabel, updatedAt, false, null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var cached = await JsonFile.ReadAsync<StandingsCache>(_cachePath, ct);
            return cached is not null
                ? new StandingsResult(cached.Rows, cached.SeasonLabel, cached.UpdatedAt, true, ex.Message)
                : new StandingsResult(Array.Empty<StandingRow>(), "", DateTimeOffset.MinValue, false, ex.Message);
        }
    }

    private static (IReadOnlyList<StandingRow> Rows, string SeasonLabel) Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("children", out var children)
            || children.ValueKind != JsonValueKind.Array
            || children.GetArrayLength() == 0)
            return (Array.Empty<StandingRow>(), "");

        var child = children[0];
        var seasonLabel = FormatSeason(
            child.TryGetProperty("abbreviation", out var abbr) ? abbr.GetString() : null);

        if (!child.TryGetProperty("standings", out var standings)
            || !standings.TryGetProperty("entries", out var entries)
            || entries.ValueKind != JsonValueKind.Array)
            return (Array.Empty<StandingRow>(), seasonLabel);

        var rows = new List<StandingRow>();
        foreach (var entry in entries.EnumerateArray())
        {
            try
            {
                var team = entry.GetProperty("team");
                var name = team.GetProperty("displayName").GetString() ?? "?";
                string? badge = null;
                if (team.TryGetProperty("logos", out var logos)
                    && logos.ValueKind == JsonValueKind.Array
                    && logos.GetArrayLength() > 0
                    && logos[0].TryGetProperty("href", out var href))
                    badge = href.GetString();

                var stats = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                if (entry.TryGetProperty("stats", out var statsArray))
                {
                    foreach (var stat in statsArray.EnumerateArray())
                    {
                        if (!stat.TryGetProperty("name", out var statName)
                            || !stat.TryGetProperty("value", out var statValue))
                            continue;
                        var key = statName.GetString();
                        if (key is null) continue;
                        if (statValue.ValueKind == JsonValueKind.Number && statValue.TryGetDouble(out var number))
                            stats[key] = (int)Math.Round(number);
                    }
                }

                int Get(string key) => stats.TryGetValue(key, out var value) ? value : 0;

                rows.Add(new StandingRow(
                    Rank: Get("rank"),
                    Team: name,
                    Badge: badge,
                    Played: Get("gamesPlayed"),
                    Won: Get("wins"),
                    Drawn: Get("ties"),
                    Lost: Get("losses"),
                    GoalsFor: Get("pointsFor"),
                    GoalsAgainst: Get("pointsAgainst"),
                    Points: Get("points")));
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or JsonException)
            {
            }
        }

        var sorted = rows.OrderBy(r => r.Rank == 0 ? int.MaxValue : r.Rank).ToList();
        return (sorted, seasonLabel);
    }

    private static string FormatSeason(string? abbreviation)
    {
        if (string.IsNullOrWhiteSpace(abbreviation)) return "";
        var parts = abbreviation.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 2 && parts[1].Length == 4
            ? $"{parts[0]}/{parts[1][2..]}"
            : abbreviation;
    }
}
