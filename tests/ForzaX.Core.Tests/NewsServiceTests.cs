using ForzaX.Core.Models;
using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class NewsServiceTests
{
    private const string OfficialUrl = "https://official.test/rss";
    private const string PressUrl = "https://press.test/rss";

    private const string OfficialFeed = """
        <rss version="2.0"><channel>
          <item>
            <title>Yeni transfer açıklandı</title>
            <link>https://official.test/haber/futbol/transfer/1</link>
            <description>Kulüpten açıklama</description>
            <pubDate>Thu, 17 Dec 2026 18:00:00 GMT</pubDate>
            <image><url>https://cdn.test/gs.jpg</url></image>
          </item>
        </channel></rss>
        """;

    private const string PressFeed = """
        <rss version="2.0"><channel>
          <item>
            <title>Yeni transfer açıklandı</title>
            <link>https://press.test/transfer</link>
            <description>Aynı haber, başka kaynak</description>
          </item>
          <item>
            <title>Fenerbahçe hazırlıklarını sürdürdü</title>
            <link>https://press.test/fb</link>
            <description>Galatasaray maçı öncesi</description>
          </item>
          <item>
            <title>Galatasaray'dan flaş hamle</title>
            <link>https://press.test/gs</link>
            <description>Kulüpten kısa bir açıklama geldi.</description>
            <pubDate>Thu, 17 Dec 2026 20:00:00 GMT</pubDate>
          </item>
          <item>
            <title>Galatasaray boş haber</title>
            <link>https://press.test/bos</link>
          </item>
        </channel></rss>
        """;

    private static readonly NewsSource[] Sources =
    {
        new("Galatasaray.org", OfficialUrl, IsOfficial: true),
        new("Basın", PressUrl, FilterGalatasaray: true)
    };

    [Fact]
    public async Task Merges_sources_filters_and_dedupes_keeping_official()
    {
        using var temp = new TempDir();
        var client = new FakeHttpHandler()
            .Map(OfficialUrl, OfficialFeed)
            .Map(PressUrl, PressFeed)
            .CreateClient();

        var service = new NewsService(client, temp.Path, Sources);
        var result = await service.GetNewsAsync();

        Assert.False(result.FromCache);
        Assert.Empty(result.Errors);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, result.Items.Count(i => i.Title == "Yeni transfer açıklandı"));

        var transfer = result.Items.Single(i => i.Title == "Yeni transfer açıklandı");
        Assert.Equal("Galatasaray.org", transfer.Source);
        Assert.Equal(NewsKind.Club, transfer.Kind);
        Assert.Equal("Futbol", transfer.Category);
        Assert.Equal("https://cdn.test/gs.jpg", transfer.ImageUrl);
        Assert.DoesNotContain(result.Items, i => i.Title.Contains("Fenerbahçe"));
        Assert.DoesNotContain(result.Items, i => i.Title == "Galatasaray boş haber");
    }

    [Fact]
    public async Task Falls_back_to_cache_when_all_sources_fail()
    {
        using var temp = new TempDir();
        var goodClient = new FakeHttpHandler()
            .Map(OfficialUrl, OfficialFeed)
            .Map(PressUrl, PressFeed)
            .CreateClient();
        var first = await new NewsService(goodClient, temp.Path, Sources).GetNewsAsync();
        Assert.NotEmpty(first.Items);

        var brokenClient = new FakeHttpHandler()
            .Fail(OfficialUrl)
            .Fail(PressUrl)
            .CreateClient();
        var second = await new NewsService(brokenClient, temp.Path, Sources).GetNewsAsync();

        Assert.True(second.FromCache);
        Assert.Equal(first.Items.Count, second.Items.Count);
        Assert.NotEmpty(second.Errors);
    }
}
