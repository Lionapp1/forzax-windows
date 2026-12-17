using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class FixtureServiceTests
{
    private const string EspnUrl = "https://site.api.espn.com/apis/site/v2/sports/soccer/tur.1/teams/432/schedule";
    private const string NextUrl = "https://www.thesportsdb.com/api/v1/json/123/eventsnext.php?id=133804";
    private const string LastUrl = "https://www.thesportsdb.com/api/v1/json/123/eventslast.php?id=133804";

    private const string EspnJson = """
        {"events":[
          {"id":"1","date":"2026-12-12T16:00Z","competitions":[{
            "competitors":[
              {"homeAway":"home","score":{"displayValue":"0"},"team":{"displayName":"Eyupspor","logos":[{"href":"https://logo.test/eyup.png"}]}},
              {"homeAway":"away","score":{"displayValue":"4"},"team":{"displayName":"Galatasaray","logos":[{"href":"https://logo.test/gs.png"}]}}
            ],
            "status":{"type":{"state":"post"}},
            "venue":{"fullName":"Eyüp Stadyumu"}
          }]},
          {"id":"2","date":"2026-12-19T16:00Z","competitions":[{
            "competitors":[
              {"homeAway":"home","team":{"displayName":"Galatasaray"}},
              {"homeAway":"away","team":{"displayName":"Alanyaspor"}}
            ],
            "status":{"type":{"state":"pre"}}
          }]}
        ]}
        """;

    private const string NextJson = """
        {"events":[{"idEvent":"9","strTimestamp":"2026-12-23T17:00:00","strEvent":"Galatasaray vs Konyaspor",
        "strHomeTeam":"Galatasaray","strAwayTeam":"Konyaspor","strLeague":"Turkish Cup",
        "strVenue":"Rams Park","strHomeTeamBadge":"https://logo.test/gs.png",
        "strAwayTeamBadge":"https://logo.test/konya.png"}]}
        """;

    private const string LastJson = """
        {"results":[{"idEvent":"10","strTimestamp":"2026-12-12T16:00:00","strEvent":"Eyupspor vs Galatasaray",
        "strHomeTeam":"Eyupspor","strAwayTeam":"Galatasaray","strLeague":"Turkish Super Lig",
        "intHomeScore":"0","intAwayScore":"4"}]}
        """;

    [Fact]
    public async Task Merges_espn_results_with_sportsdb_next_match()
    {
        using var temp = new TempDir();
        var client = new FakeHttpHandler()
            .Map(EspnUrl, EspnJson, mediaType: "application/json")
            .Map(NextUrl, NextJson, mediaType: "application/json")
            .Map(LastUrl, LastJson, mediaType: "application/json")
            .CreateClient();

        var result = await new FixtureService(client, temp.Path).GetFixturesAsync();

        Assert.False(result.FromCache);
        Assert.Empty(result.Errors);

        Assert.Equal(2, result.Upcoming.Count);
        var cup = result.Upcoming.Single(f => f.League == "Türkiye Kupası");
        Assert.Equal("Rams Park", cup.Venue);

        // ESPN sonucu ve aynı maçın TheSportsDB kopyası tekilleşmeli.
        Assert.Single(result.Results);
        var last = result.Results[0];
        Assert.Equal("0 - 4", last.ScoreText);
        Assert.Equal("G", last.ResultLetter);
        Assert.True(last.IsFinished);
    }

    [Fact]
    public async Task Falls_back_to_cache_when_sources_fail()
    {
        using var temp = new TempDir();
        var good = new FakeHttpHandler()
            .Map(EspnUrl, EspnJson, mediaType: "application/json")
            .Map(NextUrl, NextJson, mediaType: "application/json")
            .Map(LastUrl, LastJson, mediaType: "application/json")
            .CreateClient();
        var first = await new FixtureService(good, temp.Path).GetFixturesAsync();
        Assert.NotEmpty(first.Results);

        var broken = new FakeHttpHandler()
            .Fail(EspnUrl).Fail(NextUrl).Fail(LastUrl)
            .CreateClient();
        var second = await new FixtureService(broken, temp.Path).GetFixturesAsync();

        Assert.True(second.FromCache);
        Assert.Equal(first.Results.Count, second.Results.Count);
        Assert.NotEmpty(second.Errors);
    }
}
