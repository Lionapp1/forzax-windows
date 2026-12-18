using ForzaX.Core.Models;
using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class PlayerSearchServiceTests
{
    private const string TsdbSearch =
        "https://www.thesportsdb.com/api/v1/json/123/searchplayers.php?p=Icardi";
    private const string TsdbLookup =
        "https://www.thesportsdb.com/api/v1/json/123/lookupplayer.php?id=123";
    private const string EspnSearch =
        "https://site.web.api.espn.com/apis/search/v2?query=Icardi&limit=25";

    private const string TsdbSearchJson = """
        {"player":[
          {"idPlayer":"123","strPlayer":"Mauro Icardi","strTeam":"Galatasaray",
           "strNationality":"Argentina","strPosition":"Forward","dateBorn":"1993-02-19",
           "strThumb":"https://img.test/icardi.png","strHeight":"1.81 m","strWeight":"75",
           "strSport":"Soccer"}
        ]}
        """;

    private const string EspnSearchJson = """
        {"results":[
          {"type":"player","contents":[
            {"id":"167411","displayName":"Mauro Icardi","subtitle":"Galatasaray","sport":"soccer",
             "link":{"web":"https://espn.test/icardi"}},
            {"id":"99","displayName":"Başka Kişi","sport":"basketball"}
          ]}
        ]}
        """;

    private const string TsdbLookupJson = """
        {"players":[
          {"strPlayer":"Mauro Icardi","strTeam":"Galatasaray","strNationality":"Argentina",
           "strPosition":"Forward","dateBorn":"1993-02-19","strThumb":"https://img.test/icardi-big.png",
           "strCutout":"https://img.test/icardi-cutout.png","strHeight":"1.81 m (5 ft 11 in)",
           "strWeight":"75 kg","strBirthLocation":"Rosario, Argentina","strStatus":"Active",
           "strInstagram":"www.instagram.com/mauroicardi","idESPN":"167411",
           "strDescriptionTR":"Mauro Icardi, Arjantinli profesyonel futbolcudur."}
        ]}
        """;

    [Fact]
    public void Parses_tsdb_search_fields()
    {
        var players = PlayerSearchService.ParseTsdbSearch(TsdbSearchJson);

        Assert.Single(players);
        var player = players[0];
        Assert.Equal("Mauro Icardi", player.Name);
        Assert.Equal("Forvet", player.PositionGroup);
        Assert.Equal("Galatasaray", player.Team);
        Assert.Equal("https://img.test/icardi.png", player.PhotoUrl);
        Assert.Equal("123", player.TsdbId);
        Assert.Equal(1993, player.BirthDate?.Year);
    }

    [Fact]
    public void Parses_espn_search_and_skips_other_sports()
    {
        var players = PlayerSearchService.ParseEspnSearch(EspnSearchJson);

        Assert.Single(players);
        Assert.Equal("Mauro Icardi", players[0].Name);
        Assert.Equal("https://espn.test/icardi", players[0].EspnUrl);
    }

    [Fact]
    public async Task Search_merges_sources_and_dedupes_by_name()
    {
        var client = new FakeHttpHandler()
            .Map(TsdbSearch, TsdbSearchJson, mediaType: "application/json")
            .Map(EspnSearch, EspnSearchJson, mediaType: "application/json")
            .CreateClient();
        var service = new PlayerSearchService(client);

        var results = await service.SearchAsync("Icardi");

        Assert.Single(results);
        Assert.Equal("TheSportsDB", results[0].Source); // fotoğraflı kaynak önce
    }

    [Fact]
    public async Task Details_are_enriched_from_lookup()
    {
        var client = new FakeHttpHandler()
            .Map(TsdbLookup, TsdbLookupJson, mediaType: "application/json")
            .CreateClient();
        var service = new PlayerSearchService(client);

        var basic = new PlayerProfile
        {
            Id = "tsdb-123",
            Name = "Mauro Icardi",
            Team = "Galatasaray",
            TsdbId = "123"
        };

        var detailed = await service.GetDetailsAsync(basic);

        Assert.Equal("1.81 m (5 ft 11 in)", detailed.Height);
        Assert.Equal("75 kg", detailed.Weight);
        Assert.Contains("Arjantinli", detailed.Description);
        Assert.Equal("https://img.test/icardi-big.png", detailed.PhotoUrl);
        Assert.Equal("https://img.test/icardi-cutout.png", detailed.CutoutUrl);
        Assert.Equal("https://img.test/icardi-cutout.png", detailed.DetailPhotoUrl);
        Assert.Equal("Rosario, Argentina", detailed.BirthPlace);
        Assert.Equal("https://www.instagram.com/mauroicardi", detailed.InstagramUrl);
        Assert.Equal("https://www.espn.com/soccer/player/_/id/167411", detailed.EspnUrl);
    }
}
