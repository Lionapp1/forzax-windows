namespace ForzaX.Core.Models;

/// <summary>GitHub sürümlerinden okunan güncelleme bilgisi.</summary>
public sealed record ReleaseInfo
{
    public required Version Version { get; init; }
    public required string Tag { get; init; }
    public string Name { get; init; } = "";
    public string Notes { get; init; } = "";
    public required string AssetName { get; init; }
    public required string AssetUrl { get; init; }
    public required string HtmlUrl { get; init; }
    public DateTimeOffset PublishedAt { get; init; }

    public string VersionText => Version.ToString(3);
}
