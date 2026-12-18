using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class SquadServiceTests
{
    private const string Json = """
        {"athletes":[
          {"id":"3","displayName":"Barış Alper Yılmaz","jersey":"53","age":26,
           "position":{"displayName":"Forward"},"flag":{"href":"https://flag.test/tur.png","alt":"Türkiye"}},
          {"id":"1","displayName":"Günay Güvenc","jersey":"19","age":35,
           "position":{"displayName":"Goalkeeper"},"flag":{"href":"https://flag.test/tur.png","alt":"Türkiye"}},
          {"id":"2","displayName":"Davinson Sanchez","jersey":"6","age":30,
           "position":{"displayName":"Defender"},"flag":{"href":"https://flag.test/col.png","alt":"Kolombiya"}},
          {"id":"2","displayName":"Davinson Sanchez","jersey":"6","age":30,
           "position":{"displayName":"Defender"}}
        ]}
        """;

    [Fact]
    public void Parses_maps_and_sorts_players()
    {
        var players = SquadService.Parse(Json);

        Assert.Equal(3, players.Count);
        Assert.Equal("Günay Güvenc", players[0].Name);
        Assert.Equal("Kaleci", players[0].PositionGroup);
        Assert.Equal("Defans", players[1].PositionGroup);
        Assert.Equal("Forvet", players[2].PositionGroup);
        Assert.Equal("GG", players[0].Initials);
        Assert.Equal("#19", players[0].JerseyText);
        Assert.Equal("35 yaş", players[0].AgeText);
    }
}
