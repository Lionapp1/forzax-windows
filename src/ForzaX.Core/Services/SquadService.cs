using System.Text.Json;
using ForzaX.Core.Models;

namespace ForzaX.Core.Services;

public sealed record SquadResult(
    IReadOnlyList<Player> Players,
    DateTimeOffset UpdatedAt,
    bool FromCache,
    string? Error);

/// <summary>Galatasaray kadrosunu ESPN'den getirir ve önbelleğe alır.</summary>
public sealed class SquadService
{
    private const string RosterUrl =
        "https://site.api.espn.com/apis/site/v2/sports/soccer/tur.1/teams/432/roster";

    private static readonly string[] GroupOrder = { "Kaleci", "Defans", "Orta Saha", "Forvet", "Diğer" };

    private readonly HttpClient _http;
    private readonly string _cachePath;

    public SquadService(HttpClient http, string cacheDir)
    {
        _http = http;
        _cachePath = Path.Combine(cacheDir, "squad-cache.json");
    }

    public async Task<SquadResult> GetSquadAsync(bool force = false, CancellationToken ct = default)
    {
        _ = force;

        try
        {
            using var response = await _http.GetAsync(RosterUrl, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            var players = Parse(json);

            if (players.Count == 0)
                throw new InvalidOperationException("Kadro boş döndü.");

            var updatedAt = DateTimeOffset.Now;
            await JsonFile.WriteAsync(_cachePath, new SquadCache(updatedAt, players), ct);
            return new SquadResult(players, updatedAt, false, null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var cached = await JsonFile.ReadAsync<SquadCache>(_cachePath, ct);
            return cached is not null
                ? new SquadResult(cached.Players, cached.UpdatedAt, true, ex.Message)
                : new SquadResult(Array.Empty<Player>(), DateTimeOffset.MinValue, false, ex.Message);
        }
    }

    public static IReadOnlyList<Player> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("athletes", out var athletes)
            || athletes.ValueKind != JsonValueKind.Array)
            return Array.Empty<Player>();

        var players = new List<Player>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var athlete in athletes.EnumerateArray())
        {
            try
            {
                var id = athlete.TryGetProperty("id", out var idElement) ? idElement.GetString() : null;
                var name = GetString(athlete, "displayName") ?? GetString(athlete, "fullName");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) continue;
                if (!seen.Add(id)) continue;

                var rawPosition = athlete.TryGetProperty("position", out var position)
                    ? GetString(position, "displayName")
                    : null;
                var (group, label) = MapPosition(rawPosition);

                var age = athlete.TryGetProperty("age", out var ageElement) && ageElement.TryGetInt32(out var value)
                    ? value
                    : (int?)null;

                string? flagUrl = null;
                string? country = null;
                if (athlete.TryGetProperty("flag", out var flag))
                {
                    flagUrl = GetString(flag, "href");
                    country = GetString(flag, "alt");
                }

                players.Add(new Player
                {
                    Id = id,
                    Name = name!,
                    Jersey = GetString(athlete, "jersey"),
                    Position = label,
                    PositionGroup = group,
                    Age = age,
                    Country = country,
                    FlagUrl = flagUrl
                });
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
            }
        }

        return players
            .OrderBy(p => Array.IndexOf(GroupOrder, p.PositionGroup) is var index && index < 0 ? 99 : index)
            .ThenBy(p => int.TryParse(p.Jersey, out var number) ? number : 999)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static (string Group, string Label) MapPosition(string? position)
    {
        var value = (position ?? "").ToLowerInvariant();

        if (value.Contains("keeper")) return ("Kaleci", "Kaleci");
        if (value.Contains("defend") || value.Contains("back")) return ("Defans", "Defans");
        if (value.Contains("midfield")) return ("Orta Saha", "Orta Saha");
        if (value.Contains("forward") || value.Contains("attack") || value.Contains("striker") || value.Contains("wing"))
            return ("Forvet", "Forvet");

        return ("Diğer", string.IsNullOrWhiteSpace(position) ? "Oyuncu" : position!);
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
