using System.Globalization;
using System.Text.Json;
using ForzaX.Core.Models;

namespace ForzaX.Core.Services;

/// <summary>Fikstür ve sonuç yükleme sonucu.</summary>
public sealed record FixturesResult(
    IReadOnlyList<Fixture> Upcoming,
    IReadOnlyList<Fixture> Results,
    DateTimeOffset UpdatedAt,
    bool FromCache,
    IReadOnlyList<string> Errors);

/// <summary>
/// Galatasaray maçlarını ESPN (oynanmış maçlar) ve TheSportsDB (sıradaki maç)
/// üzerinden gerçek verilerle getirir.
/// </summary>
public sealed class FixtureService
{
    private const string EspnScheduleUrl =
        "https://site.api.espn.com/apis/site/v2/sports/soccer/tur.1/teams/432/schedule";
    private const string TsdbNextUrl =
        "https://www.thesportsdb.com/api/v1/json/123/eventsnext.php?id=133804";
    private const string TsdbLastUrl =
        "https://www.thesportsdb.com/api/v1/json/123/eventslast.php?id=133804";

    private readonly HttpClient _http;
    private readonly string _cachePath;

    public FixtureService(HttpClient http, string cacheDir)
    {
        _http = http;
        _cachePath = Path.Combine(cacheDir, "fixtures-cache.json");
    }

    public async Task<FixturesResult> GetFixturesAsync(bool force = false, CancellationToken ct = default)
    {
        _ = force;

        var espnTask = FetchEspnAsync(ct);
        var nextTask = FetchSportsDbAsync(TsdbNextUrl, "events", ct);
        var lastTask = FetchSportsDbAsync(TsdbLastUrl, "results", ct);
        await Task.WhenAll(espnTask, nextTask, lastTask);

        var espn = await espnTask;
        var next = await nextTask;
        var last = await lastTask;

        var errors = new List<string>();
        if (espn.Error is not null) errors.Add($"ESPN: {espn.Error}");
        if (next.Error is not null) errors.Add($"TheSportsDB: {next.Error}");
        if (last.Error is not null) errors.Add($"TheSportsDB: {last.Error}");

        var espnAll = espn.Items ?? Array.Empty<Fixture>();
        var upcoming = espnAll.Where(f => !f.IsFinished).ToList();
        var results = espnAll.Where(f => f.IsFinished).ToList();

        foreach (var fixture in next.Items ?? Array.Empty<Fixture>())
        {
            if (upcoming.All(existing => !IsSameMatch(existing, fixture)))
                upcoming.Add(fixture);
        }

        foreach (var fixture in last.Items ?? Array.Empty<Fixture>())
        {
            if (results.All(existing => !IsSameMatch(existing, fixture)))
                results.Add(fixture);
        }

        if (upcoming.Count == 0 && results.Count == 0)
        {
            var cached = await JsonFile.ReadAsync<FixturesCache>(_cachePath, ct);
            if (cached is not null)
                return new FixturesResult(cached.Upcoming, cached.Results, cached.UpdatedAt, true, errors);

            errors.Add("Fikstür verisine ulaşılamadı.");
            return new FixturesResult(Array.Empty<Fixture>(), Array.Empty<Fixture>(),
                DateTimeOffset.MinValue, false, errors);
        }

        var sortedUpcoming = upcoming.OrderBy(f => f.Kickoff).Take(10).ToList();
        var sortedResults = results.OrderByDescending(f => f.Kickoff).Take(40).ToList();
        var updatedAt = DateTimeOffset.Now;

        await JsonFile.WriteAsync(_cachePath, new FixturesCache(updatedAt, sortedUpcoming, sortedResults), ct);

        return new FixturesResult(sortedUpcoming, sortedResults, updatedAt, false, errors);
    }

    private async Task<SourceResult<IReadOnlyList<Fixture>>> FetchEspnAsync(CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync(EspnScheduleUrl, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return new SourceResult<IReadOnlyList<Fixture>>(ParseEspn(json), null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new SourceResult<IReadOnlyList<Fixture>>(null, ex.Message);
        }
    }

    private async Task<SourceResult<IReadOnlyList<Fixture>>> FetchSportsDbAsync(
        string url, string arrayName, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return new SourceResult<IReadOnlyList<Fixture>>(ParseSportsDb(json, arrayName), null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new SourceResult<IReadOnlyList<Fixture>>(null, ex.Message);
        }
    }

    private static IReadOnlyList<Fixture> ParseEspn(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("events", out var events) || events.ValueKind != JsonValueKind.Array)
            return Array.Empty<Fixture>();

        var fixtures = new List<Fixture>();
        foreach (var element in events.EnumerateArray())
        {
            try
            {
                var id = element.GetProperty("id").GetString() ?? Guid.NewGuid().ToString("N");
                var kickoff = ParseUtc(element.GetProperty("date").GetString());
                if (kickoff is null) continue;

                var competition = element.GetProperty("competitions")[0];
                var competitors = competition.GetProperty("competitors");

                string? homeTeam = null, awayTeam = null, homeBadge = null, awayBadge = null;
                int? homeScore = null, awayScore = null;

                foreach (var competitor in competitors.EnumerateArray())
                {
                    var team = competitor.GetProperty("team");
                    var name = team.TryGetProperty("displayName", out var n) ? n.GetString() : null;
                    var side = competitor.TryGetProperty("homeAway", out var ha) ? ha.GetString() : null;
                    var badge = ReadLogo(team);
                    var score = ReadScore(competitor);

                    if (string.Equals(side, "home", StringComparison.OrdinalIgnoreCase))
                    {
                        homeTeam = name; homeBadge = badge; homeScore = score;
                    }
                    else
                    {
                        awayTeam = name; awayBadge = badge; awayScore = score;
                    }
                }

                if (homeTeam is null || awayTeam is null) continue;

                var state = competition.TryGetProperty("status", out var status)
                            && status.TryGetProperty("type", out var type)
                            && type.TryGetProperty("state", out var s)
                    ? s.GetString()
                    : null;

                // Yalnızca bitmiş maçlar sonuç sayılır; ESPN gelecek maçlara da "0" yazabiliyor.
                var finished = state is null
                    ? homeScore.HasValue && awayScore.HasValue
                    : string.Equals(state, "post", StringComparison.OrdinalIgnoreCase);

                string? venue = null;
                if (competition.TryGetProperty("venue", out var venueElement)
                    && venueElement.TryGetProperty("fullName", out var venueName))
                    venue = venueName.GetString();

                fixtures.Add(new Fixture
                {
                    Id = "espn-" + id,
                    League = "Süper Lig",
                    Kickoff = kickoff.Value,
                    HomeTeam = homeTeam,
                    AwayTeam = awayTeam,
                    HomeBadge = homeBadge,
                    AwayBadge = awayBadge,
                    HomeScore = finished ? homeScore : null,
                    AwayScore = finished ? awayScore : null,
                    Venue = venue,
                    IsFinished = finished
                });
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or JsonException)
            {
                // Tek bozuk kayıt tüm listeyi düşürmesin.
            }
        }

        return fixtures;
    }

    private static IReadOnlyList<Fixture> ParseSportsDb(string json, string arrayName)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty(arrayName, out var events) || events.ValueKind != JsonValueKind.Array)
            return Array.Empty<Fixture>();

        var fixtures = new List<Fixture>();
        foreach (var element in events.EnumerateArray())
        {
            try
            {
                var kickoff = ParseUtc(GetString(element, "strTimestamp"))
                              ?? ParseUtc(GetString(element, "dateEvent") is { } d
                                  ? d + "T" + (GetString(element, "strTime") ?? "00:00:00")
                                  : null);
                if (kickoff is null) continue;

                var home = GetString(element, "strHomeTeam");
                var away = GetString(element, "strAwayTeam");
                if (home is null || away is null) continue;

                var homeScore = GetInt(element, "intHomeScore");
                var awayScore = GetInt(element, "intAwayScore");

                fixtures.Add(new Fixture
                {
                    Id = "tsdb-" + (GetString(element, "idEvent") ?? kickoff.Value.ToUnixTimeSeconds().ToString()),
                    League = MapLeague(GetString(element, "strLeague")),
                    Kickoff = kickoff.Value,
                    HomeTeam = home,
                    AwayTeam = away,
                    HomeBadge = GetString(element, "strHomeTeamBadge"),
                    AwayBadge = GetString(element, "strAwayTeamBadge"),
                    HomeScore = homeScore,
                    AwayScore = awayScore,
                    Venue = GetString(element, "strVenue"),
                    IsFinished = arrayName == "results" || (homeScore.HasValue && awayScore.HasValue)
                });
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
            }
        }

        return fixtures;
    }

    private static string? ReadLogo(JsonElement team)
    {
        if (!team.TryGetProperty("logos", out var logos) || logos.ValueKind != JsonValueKind.Array) return null;
        foreach (var logo in logos.EnumerateArray())
        {
            if (logo.TryGetProperty("href", out var href)) return href.GetString();
        }
        return null;
    }

    private static int? ReadScore(JsonElement competitor)
    {
        if (!competitor.TryGetProperty("score", out var score)) return null;
        if (score.TryGetProperty("displayValue", out var display)
            && int.TryParse(display.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            return value;
        return null;
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? GetInt(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)) return number;
        if (value.ValueKind == JsonValueKind.String
            && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            return parsed;
        return null;
    }

    private static DateTimeOffset? ParseUtc(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var value)
            ? value
            : null;
    }

    private static bool IsSameMatch(Fixture a, Fixture b)
    {
        if (Math.Abs((a.Kickoff - b.Kickoff).TotalHours) >= 30) return false;

        var aNames = new[] { a.HomeTeam, a.AwayTeam };
        var bNames = new[] { b.HomeTeam, b.AwayTeam };
        return aNames.Any(x => bNames.Any(y =>
            x.Contains(y, StringComparison.OrdinalIgnoreCase)
            || y.Contains(x, StringComparison.OrdinalIgnoreCase)));
    }

    public static string MapLeague(string? league) => league switch
    {
        null or "" => "Maç",
        "Turkish Super Lig" => "Süper Lig",
        "Turkish Cup" => "Türkiye Kupası",
        "UEFA Champions League" => "Şampiyonlar Ligi",
        "UEFA Europa League" => "UEFA Avrupa Ligi",
        "UEFA Conference League" => "Konferans Ligi",
        _ => league
    };

    private sealed record SourceResult<T>(T? Items, string? Error);
}
