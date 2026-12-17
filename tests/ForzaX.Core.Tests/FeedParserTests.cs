using ForzaX.Core.Feeds;
using ForzaX.Core.Text;

namespace ForzaX.Core.Tests;

public class FeedParserTests
{
    private static readonly Uri BaseUri = new("https://www.galatasaray.org/xml/gs.rss");

    [Fact]
    public void Parses_rss_item_with_image_relative_link_and_date()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss version="2.0" xmlns:media="http://search.yahoo.com/mrss/">
              <channel>
                <title>Test</title>
                <item>
                  <title>Galatasaray &amp; zafer</title>
                  <link>/haber/futbol/test/1</link>
                  <description><![CDATA[<p>Güzel <b>haber</b> metni</p>]]></description>
                  <pubDate>Thu, 17 Dec 2026 18:41:00 GMT</pubDate>
                  <image><url>https://cdn.example.com/official.jpg</url></image>
                </item>
                <item>
                  <title>İkinci haber</title>
                  <link>https://example.com/2</link>
                  <description>Özet</description>
                  <media:thumbnail url="https://cdn.example.com/thumb.jpg" />
                </item>
              </channel>
            </rss>
            """;

        var entries = FeedParser.Parse(xml, BaseUri);

        Assert.Equal(2, entries.Count);
        Assert.Equal("Galatasaray & zafer", entries[0].Title);
        Assert.Equal("https://www.galatasaray.org/haber/futbol/test/1", entries[0].Link);
        Assert.Equal("https://cdn.example.com/official.jpg", entries[0].ImageUrl);
        Assert.Equal("Güzel haber metni", entries[0].Summary);
        Assert.Equal(2026, entries[0].PublishedAt?.Year);
        Assert.Equal("https://cdn.example.com/thumb.jpg", entries[1].ImageUrl);
    }

    [Fact]
    public void Falls_back_to_img_tag_in_description()
    {
        const string xml = """
            <rss version="2.0"><channel><item>
              <title>Görsel</title>
              <link>https://example.com/3</link>
              <description><![CDATA[<img src="https://cdn.example.com/in-desc.png"/>Metin]]></description>
            </item></channel></rss>
            """;

        var entries = FeedParser.Parse(xml, BaseUri);

        Assert.Single(entries);
        Assert.Equal("https://cdn.example.com/in-desc.png", entries[0].ImageUrl);
    }

    [Fact]
    public void Parses_atom_entry()
    {
        const string xml = """
            <feed xmlns="http://www.w3.org/2005/Atom">
              <title>Atom</title>
              <entry>
                <title>Atom haberi</title>
                <link rel="alternate" href="https://example.com/atom/1" />
                <summary>Atom özeti</summary>
                <published>2026-12-17T10:00:00Z</published>
              </entry>
            </feed>
            """;

        var entries = FeedParser.Parse(xml, BaseUri);

        Assert.Single(entries);
        Assert.Equal("Atom haberi", entries[0].Title);
        Assert.Equal("https://example.com/atom/1", entries[0].Link);
        Assert.Equal("Atom özeti", entries[0].Summary);
        Assert.Equal(DateTimeOffset.Parse("2026-12-17T10:00:00Z"), entries[0].PublishedAt);
    }

    [Fact]
    public void Ignores_broken_items()
    {
        const string xml = """
            <rss version="2.0"><channel>
              <item><title>Linksiz</title></item>
              <item><link>https://example.com/x</link></item>
              <item><title>Sağlam</title><link>https://example.com/saglam</link></item>
            </channel></rss>
            """;

        var entries = FeedParser.Parse(xml, BaseUri);

        Assert.Single(entries);
        Assert.Equal("Sağlam", entries[0].Title);
    }

    [Fact]
    public void Cleaner_decodes_entities_and_shortens()
    {
        Assert.Equal("A & B", TextCleaner.CleanHtml("<p>A &amp; B</p>"));
        var longText = new string('a', 500);
        var shortened = TextCleaner.Shorten(longText, 100);
        Assert.NotNull(shortened);
        Assert.True(shortened!.Length <= 101);
        Assert.EndsWith("…", shortened);
    }
}
