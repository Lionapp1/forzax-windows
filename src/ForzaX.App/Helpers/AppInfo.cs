using System.Reflection;

namespace ForzaX.Helpers;

/// <summary>Uygulama kimliği ve güncelleme kaynağı bilgileri.</summary>
public static class AppInfo
{
    public const string GitHubOwner = "Lionapp1";
    public const string GitHubRepo = "forzax-windows";
    public const string RepoUrl = $"https://github.com/{GitHubOwner}/{GitHubRepo}";
    public const string ReleasesUrl = RepoUrl + "/releases";

    public static Version Version { get; } =
        Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(1, 0, 0, 0);

    public static string VersionText => new Version(
        Version.Major, Version.Minor, Math.Max(Version.Build, 0)).ToString(3);
}
