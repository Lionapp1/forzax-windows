using ForzaX.Core.Models;
using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class ArticleReaderServiceTests
{
    private const string ArticleUrl = "https://example.com/haber/derbi";

    private const string Html = """
        <!DOCTYPE html>
        <html>
        <head>
          <meta property="og:title" content="Derbi zaferi" />
          <meta property="og:image" content="/images/derbi.jpg" />
          <title>Derbi zaferi - Örnek</title>
        </head>
        <body>
          <header><p>Menü ve logo alanı burada uzun uzun duruyor.</p></header>
          <nav><p>Ana sayfa haberler fikstür puan durumu</p></nav>
          <main>
            <article>
              <h1>Derbi zaferi</h1>
              <p>Galatasaray, derbide rakibini 3-1 mağlup ederek zirvedeki yerini korudu.</p>
              <h2>Maçın özeti</h2>
              <p>İkinci yarıda baskısını artıran sarı-kırmızılılar, iki gol daha buldu.</p>
              <blockquote>Teknik direktör: Takımın karakteri sahaya yansıdı.</blockquote>
              <div class="related-news">
                <p>İlgili haber: Bir başka haber metni burada yer alıyor ve uzun.</p>
              </div>
              <p>Kısa.</p>
              <p>Çerez politikasını kabul etmek için tıklayın ve devam edin lütfen.</p>
            </article>
          </main>
          <footer><p>Telif hakkı 2026 Örnek Haber Ajansı tüm hakları saklıdır.</p></footer>
        </body>
        </html>
        """;

    [Fact]
    public void Extracts_readable_blocks_and_skips_noise()
    {
        var article = ArticleReaderService.Extract(ArticleUrl, Html, "Yedek başlık");

        Assert.Equal("Derbi zaferi", article.Title);
        Assert.Equal("https://example.com/images/derbi.jpg", article.ImageUrl);
        Assert.True(article.HasContent);
        Assert.Null(article.Error);

        Assert.Contains(article.Blocks, b => b.Kind == ArticleBlockKind.Heading && b.Text == "Maçın özeti");
        Assert.Contains(article.Blocks, b => b.Kind == ArticleBlockKind.Quote);
        Assert.Contains(article.Blocks, b => b.Text.Contains("3-1 mağlup"));

        Assert.DoesNotContain(article.Blocks, b => b.Text.Contains("İlgili haber"));
        Assert.DoesNotContain(article.Blocks, b => b.Text.Contains("Çerez"));
        Assert.DoesNotContain(article.Blocks, b => b.Text == "Kısa.");
        Assert.DoesNotContain(article.Blocks, b => b.Text.Contains("Telif"));
    }

    [Fact]
    public void Falls_back_to_title_when_page_has_nothing()
    {
        var article = ArticleReaderService.Extract(ArticleUrl, "<html><body><nav>x</nav></body></html>", "Yedek başlık");

        Assert.Equal("Yedek başlık", article.Title);
        Assert.False(article.HasContent);
        Assert.NotNull(article.Error);
    }

    [Fact]
    public void Uses_json_ld_article_body_when_available()
    {
        const string html = """
            <html>
            <head>
              <script type="application/ld+json">
              {"@type":"NewsArticle","headline":"Json haber",
               "articleBody":"Birinci paragraf burada uzun uzun anlatılıyor ve yeterince uzun bir metin.\nİkinci paragraf da devam ediyor ve yine yeterince uzun bir metin içeriyor."}
              </script>
            </head>
            <body><nav>menü</nav><div id="x"><p>Kısa.</p></div></body>
            </html>
            """;

        var article = ArticleReaderService.Extract(ArticleUrl, html, "Yedek");

        Assert.Equal(2, article.Blocks.Count);
        Assert.StartsWith("Birinci", article.Blocks[0].Text);
        Assert.StartsWith("İkinci", article.Blocks[1].Text);
    }

    [Fact]
    public async Task Caches_successful_articles()
    {
        using var temp = new TempDir();
        var handler = new FakeHttpHandler().Map(ArticleUrl, Html, mediaType: "text/html");
        var client = handler.CreateClient();
        var service = new ArticleReaderService(client, temp.Path);

        var first = await service.GetArticleAsync(ArticleUrl, "Yedek");
        var second = await service.GetArticleAsync(ArticleUrl, "Yedek");

        Assert.True(first.HasContent);
        Assert.Equal(first.Blocks.Count, second.Blocks.Count);
        Assert.Equal(1, handler.RequestCount);
    }
}
