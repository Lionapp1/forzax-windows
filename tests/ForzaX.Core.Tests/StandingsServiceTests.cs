using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class StandingsServiceTests
{
    private const string Json = """
        {"children":[{
          "name":"2026/2027 Turkish Super Lig",
          "abbreviation":"2026-2027",
          "standings":{"entries":[
            {"team":{"displayName":"Trabzonspor","logos":[{"href":"https://logo.test/ts.png"}]},
             "stats":[{"name":"rank","value":2},{"name":"gamesPlayed","value":15},{"name":"wins","value":10},
                      {"name":"ties","value":4},{"name":"losses","value":1},{"name":"pointsFor","value":32},
                      {"name":"pointsAgainst","value":14},{"name":"points","value":34}]},
            {"team":{"displayName":"Galatasaray","logos":[{"href":"https://logo.test/gs.png"}]},
             "stats":[{"name":"rank","value":1},{"name":"gamesPlayed","value":15},{"name":"wins","value":12},
                      {"name":"ties","value":2},{"name":"losses","value":1},{"name":"pointsFor","value":37},
                      {"name":"pointsAgainst","value":19},{"name":"points","value":38}]}
          ]}
        }]}
        """;

    [Fact]
    public async Task Parses_sorts_and_flags_galatasaray()
    {
        using var temp = new TempDir();
        var season = StandingsService.CurrentSeasonYear(DateTimeOffset.Now);
        var url = $"https://site.api.espn.com/apis/v2/sports/soccer/tur.1/standings?season={season}";
        var client = new FakeHttpHandler().Map(url, Json, mediaType: "application/json").CreateClient();

        var result = await new StandingsService(client, temp.Path).GetStandingsAsync();

        Assert.Null(result.Error);
        Assert.Equal("2026/27", result.SeasonLabel);
        Assert.Equal(2, result.Rows.Count);
        Assert.Equal("Galatasaray", result.Rows[0].Team);
        Assert.True(result.Rows[0].IsGalatasaray);
        Assert.Equal(38, result.Rows[0].Points);
        Assert.Equal(18, result.Rows[0].GoalDifference);
        Assert.Equal("+18", result.Rows[0].GoalDifferenceText);
        Assert.False(result.Rows[1].IsGalatasaray);
    }

    [Fact]
    public void Season_starts_in_july()
    {
        Assert.Equal(2026, StandingsService.CurrentSeasonYear(new DateTimeOffset(2026, 12, 17, 0, 0, 0, TimeSpan.Zero)));
        Assert.Equal(2025, StandingsService.CurrentSeasonYear(new DateTimeOffset(2026, 5, 17, 0, 0, 0, TimeSpan.Zero)));
    }
}
