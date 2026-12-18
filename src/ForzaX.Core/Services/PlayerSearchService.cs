using System.Globalization;
using System.Text.Json;
using ForzaX.Core.Models;
using ForzaX.Core.Text;

namespace ForzaX.Core.Services;

/// <summary>
/// Futbolcu arama: TheSportsDB (fotoğraf, milliyet, doğum tarihi, boy/kilo, biyografi)
/// ve ESPN arama sonuçlarını birleştirir. Detaylar istek üzerine zenginleştirilir.
/// </summary>
public sealed class PlayerSearchService
{
    private const string TsdbSearchUrl =
        "https://www.thesportsdb.com/api/v1/json/123/searchplayers.php?p={0}";
    private const string TsdbLookupUrl =
        "https://www.thesportsdb.com/api/v1/json/123/lookupplayer.php?id={0}";
    private const string EspnSearchUrl =
        "https://site.web.api.espn.com/apis/search/v2?query={0}&limit=25";

    private readonly HttpClient _http;
    private readonly Dictionary<string, PlayerProfile> _detailsCache = new(StringComparer.Ordinal);

    public PlayerSearchService(HttpClient http)
    {
        _http = http;
    }

    public async Task<IReadOnlyList<PlayerProfile>> SearchAsync(string query, CancellationToken ct = default)
    {
        query = (query ?? "").Trim();
        if (query.Length < 2) return Array.Empty<PlayerProfile>();

        var encoded = Uri.EscapeDataString(query);
        var tsdbTask = FetchAsync(string.Format(CultureInfo.InvariantCulture, TsdbSearchUrl, encoded),
            ParseTsdbSearch, ct);
        var espnTask = FetchAsync(string.Format(CultureInfo.InvariantCulture, EspnSearchUrl, encoded),
            ParseEspnSearch, ct);
        await Task.WhenAll(tsdbTask, espnTask);

        var merged = new List<PlayerProfile>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var player in (await tsdbTask).Concat(await espnTask))
        {
            var key = NameKey(player.Name);
            if (key.Length == 0 || !seen.Add(key)) continue;
            merged.Add(player);
            if (merged.Count >= 60) break;
        }

        return merged;
    }

    /// <summary>Kayıt için detayları (biyografi, boy, kilo, fotoğraf) getirir.</summary>
    public async Task<PlayerProfile> GetDetailsAsync(PlayerProfile player, CancellationToken ct = default)
    {
        if (_detailsCache.TryGetValue(player.Id, out var cached)) return cached;

        var enriched = player;
        try
        {
            var tsdbId = player.TsdbId;

            if (string.IsNullOrWhiteSpace(tsdbId) && !string.IsNullOrWhiteSpace(player.Name))
            {
                var candidates = await FetchAsync(
                    string.Format(CultureInfo.InvariantCulture, TsdbSearchUrl,
                        Uri.EscapeDataString(player.Name)),
                    ParseTsdbSearch, ct);

                var key = NameKey(player.Name);
                var best = candidates.FirstOrDefault(c => NameKey(c.Name) == key)
                           ?? candidates.FirstOrDefault(c =>
                               NameKey(c.Name).Contains(key, StringComparison.Ordinal)
                               || key.Contains(NameKey(c.Name), StringComparison.Ordinal));

                if (best is not null)
                {
                    tsdbId = best.TsdbId;
                    enriched = enriched with
                    {
                        PhotoUrl = enriched.PhotoUrl ?? best.PhotoUrl,
                        Nationality = enriched.Nationality ?? best.Nationality,
                        Team = enriched.Team ?? best.Team,
                        BirthDate = enriched.BirthDate ?? best.BirthDate
                    };
                }
            }

            if (!string.IsNullOrWhiteSpace(tsdbId))
                enriched = await LookupAsync(enriched, tsdbId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Detay zenginleştirme başarısız olsa da temel bilgiler gösterilir.
        }

        _detailsCache[player.Id] = enriched;
        return enriched;
    }

    private async Task<PlayerProfile> LookupAsync(PlayerProfile player, string tsdbId, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, TsdbLookupUrl, Uri.EscapeDataString(tsdbId));
        using var response = await _http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (!doc.RootElement.TryGetProperty("players", out var players)
            || players.ValueKind != JsonValueKind.Array
            || players.GetArrayLength() == 0)
            return player;

        var element = players[0];
        var (group, label) = Positions.Map(GetString(element, "strPosition"));
        var description = GetString(element, "strDescriptionTR") ?? GetString(element, "strDescriptionEN");

        return player with
        {
            TsdbId = tsdbId,
            Team = GetString(element, "strTeam") ?? player.Team,
            Nationality = GetString(element, "strNationality") ?? player.Nationality,
            Position = string.IsNullOrWhiteSpace(player.Position) ? label : player.Position,
            PositionGroup = player.PositionGroup == "Diğer" ? group : player.PositionGroup,
            BirthDate = ParseDate(GetString(element, "dateBorn")) ?? player.BirthDate,
            Height = GetString(element, "strHeight") ?? player.Height,
            Weight = GetString(element, "strWeight") ?? player.Weight,
            PhotoUrl = GetString(element, "strThumb") ?? player.PhotoUrl,
            CutoutUrl = GetString(element, "strCutout") ?? player.CutoutUrl,
            Description = CleanDescription(description) ?? player.Description,
            AlternateName = GetString(element, "strPlayerAlternate") ?? player.AlternateName,
            BirthPlace = GetString(element, "strBirthLocation") ?? player.BirthPlace,
            Gender = GetString(element, "strGender") ?? player.Gender,
            Status = GetString(element, "strStatus") ?? player.Status,
            InstagramUrl = SocialUrl(GetString(element, "strInstagram")) ?? player.InstagramUrl,
            TwitterUrl = SocialUrl(GetString(element, "strTwitter")) ?? player.TwitterUrl,
            FacebookUrl = SocialUrl(GetString(element, "strFacebook")) ?? player.FacebookUrl,
            WebsiteUrl = SocialUrl(GetString(element, "strWebsite")) ?? player.WebsiteUrl,
            EspnUrl = player.EspnUrl ?? BuildEspnUrl(GetString(element, "idESPN"))
        };
    }

    private async Task<IReadOnlyList<PlayerProfile>> FetchAsync(
        string url,
        Func<string, IReadOnlyList<PlayerProfile>> parser,
        CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            return parser(json);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return Array.Empty<PlayerProfile>();
        }
    }

    public static IReadOnlyList<PlayerProfile> ParseTsdbSearch(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("player", out var players)
            || players.ValueKind != JsonValueKind.Array)
            return Array.Empty<PlayerProfile>();

        var result = new List<PlayerProfile>();
        foreach (var element in players.EnumerateArray())
        {
            var name = GetString(element, "strPlayer");
            if (string.IsNullOrWhiteSpace(name)) continue;

            var sport = GetString(element, "strSport");
            if (!string.IsNullOrWhiteSpace(sport)
                && !sport.Equals("Soccer", StringComparison.OrdinalIgnoreCase)
                && !sport.Contains("football", StringComparison.OrdinalIgnoreCase))
                continue;

            var (group, label) = Positions.Map(GetString(element, "strPosition"));
            var id = GetString(element, "idPlayer");

            result.Add(new PlayerProfile
            {
                Id = "tsdb-" + (id ?? name),
                Name = name,
                Team = GetString(element, "strTeam"),
                Nationality = GetString(element, "strNationality"),
                Position = label,
                PositionGroup = group,
                BirthDate = ParseDate(GetString(element, "dateBorn")),
                Height = GetString(element, "strHeight"),
                Weight = GetString(element, "strWeight"),
                PhotoUrl = GetString(element, "strThumb"),
                Source = "TheSportsDB",
                TsdbId = id
            });
        }

        return result;
    }

    public static IReadOnlyList<PlayerProfile> ParseEspnSearch(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var results)
            || results.ValueKind != JsonValueKind.Array)
            return Array.Empty<PlayerProfile>();

        var players = new List<PlayerProfile>();
        foreach (var group in results.EnumerateArray())
        {
            if (!group.TryGetProperty("contents", out var contents)
                || contents.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var element in contents.EnumerateArray())
            {
                var sport = GetString(element, "sport");
                if (!string.IsNullOrWhiteSpace(sport)
                    && !sport.Equals("soccer", StringComparison.OrdinalIgnoreCase))
                    continue;

                var name = GetString(element, "displayName");
                if (string.IsNullOrWhiteSpace(name)) continue;

                var id = GetString(element, "id") ?? name;
                var team = GetString(element, "subtitle");
                string? web = null;
                if (element.TryGetProperty("link", out var link))
                    web = GetString(link, "web");

                players.Add(new PlayerProfile
                {
                    Id = "espn-" + id,
                    Name = name,
                    Team = team,
                    EspnUrl = web,
                    Source = "ESPN"
                });
            }
        }

        return players;
    }

    private static string NameKey(string name) =>
        new(TurkishText.Lower(name).Where(char.IsLetterOrDigit).ToArray());

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static DateTimeOffset? ParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces, out var value)
            ? value
            : null;
    }

    private static string? CleanDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return null;
        var text = description.Replace("\r\n", "\n").Trim();
        return text.Length > 4000 ? text[..4000] + "…" : text;
    }

    private static string? SocialUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        raw = raw.Trim();
        return raw.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? raw : "https://" + raw;
    }

    private static string? BuildEspnUrl(string? espnId) =>
        string.IsNullOrWhiteSpace(espnId) ? null : $"https://www.espn.com/soccer/player/_/id/{espnId}";
}
