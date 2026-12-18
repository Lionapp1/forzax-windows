using ForzaX.Core.Models;
using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class EditorialServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private static NewsItem Item(
        string title, string source, int hoursAgo,
        string? summary = null, NewsKind kind = NewsKind.Press) => new()
    {
        Id = title,
        Title = title,
        Summary = summary,
        Url = "https://example.com/" + Uri.EscapeDataString(title),
        Source = source,
        Kind = kind,
        PublishedAt = Now.AddHours(-hoursAgo)
    };

    [Fact]
    public void Groups_same_story_and_keeps_distinct_stories_separate()
    {
        var news = new[]
        {
            Item("Galatasaray'a kanat transferi: Yıldız isimle anlaşma", "Hürriyet", 1,
                "Kanat oyuncusu için görüşmeler sürüyor."),
            Item("Galatasaray kanat transferinde anlaşmaya vardı", "Fotomaç", 2),
            Item("Antrenman raporu: Takım hazırlıklarını sürdürdü", "Galatasaray.org", 3,
                kind: NewsKind.Club),
            Item("Fenerbahçe derbisi öncesi hakem açıklaması", "Sabah", 4)
        };

        var digest = EditorialService.Build(news, Now);

        Assert.NotNull(digest);
        Assert.Equal(3, digest!.Entries.Count);

        var transfer = digest.Entries[0];
        Assert.Contains("transfer", transfer.Title.ToLowerInvariant());
        Assert.Contains("Hürriyet", transfer.Sources);
        Assert.Contains("Fotomaç", transfer.Sources);
        Assert.Contains("forzaX ÖZEL", digest.PlainText);
        Assert.Contains(transfer.Title, digest.PlainText);
    }

    [Fact]
    public void Returns_null_for_empty_feed()
    {
        Assert.Null(EditorialService.Build(Array.Empty<NewsItem>(), Now));
    }

    [Fact]
    public void Digest_is_reused_for_two_hours_then_regenerated()
    {
        using var temp = new TempDir();
        var news = new[]
        {
            Item("Galatasaray'da yeni transfer atağı", "Hürriyet", 1),
            Item("Galatasaray idmanda hazırlık", "Galatasaray.org", 2, kind: NewsKind.Club)
        };

        var service = new EditorialService(temp.Path);
        var first = service.GetDigest(news, Now);
        Assert.NotNull(first);

        var withinTwoHours = service.GetDigest(news, Now.AddHours(1));
        Assert.Equal(first!.GeneratedAt, withinTwoHours!.GeneratedAt);

        var afterTwoHours = service.GetDigest(news, Now.AddHours(3));
        Assert.NotEqual(first.GeneratedAt, afterTwoHours!.GeneratedAt);

        // Yeni servis örneği diskteki önbelleği kullanmalı.
        var fresh = new EditorialService(temp.Path);
        var fromCache = fresh.GetDigest(news, Now.AddHours(4));
        Assert.Equal(afterTwoHours.GeneratedAt, fromCache!.GeneratedAt);
    }
}
