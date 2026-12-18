using System.IO.Compression;
using ForzaX.Core.Services;

namespace ForzaX.Core.Tests;

public class UpdateServiceTests
{
    private const string ReleaseUrl = "https://api.github.com/repos/Lionapp1/forzax-windows/releases/latest";
    private const string AssetUrl = "https://github.com/Lionapp1/forzax-windows/releases/download/v2.1.0/forzaX-win-x64.zip";

    private const string ReleaseJson = """
        {"tag_name":"v2.1.0","name":"forzaX 2.1","body":"- Hızlandırıldı",
         "html_url":"https://github.com/Lionapp1/forzax-windows/releases/tag/v2.1.0",
         "published_at":"2026-12-01T10:00:00Z",
         "assets":[{"name":"forzaX-win-x64.zip","browser_download_url":"https://github.com/Lionapp1/forzax-windows/releases/download/v2.1.0/forzaX-win-x64.zip"}]}
        """;

    [Fact]
    public async Task Finds_newer_release_with_zip_asset()
    {
        var client = new FakeHttpHandler()
            .Map(ReleaseUrl, ReleaseJson, mediaType: "application/json")
            .CreateClient();
        var service = new UpdateService(client, "Lionapp1", "forzax-windows", new Version(1, 0, 0, 0));

        var release = await service.CheckAsync();

        Assert.NotNull(release);
        Assert.Equal(new Version(2, 1, 0), release!.Version);
        Assert.Equal("forzaX-win-x64.zip", release.AssetName);
        Assert.Equal(AssetUrl, release.AssetUrl);
    }

    [Fact]
    public async Task Returns_null_when_current_version_is_newer_or_equal()
    {
        var client = new FakeHttpHandler()
            .Map(ReleaseUrl, ReleaseJson, mediaType: "application/json")
            .CreateClient();
        var service = new UpdateService(client, "Lionapp1", "forzax-windows", new Version(2, 1, 0));

        Assert.Null(await service.CheckAsync());
    }

    [Theory]
    [InlineData("v2.1.0", "2.1.0")]
    [InlineData("1.4", "1.4.0")]
    [InlineData("v3.0.0-beta1", "3.0.0")]
    public void Parses_tags(string tag, string expected)
    {
        Assert.True(UpdateService.TryParseVersion(tag, out var version));
        Assert.Equal(Version.Parse(expected), version);
    }

    [Fact]
    public async Task Downloads_extracts_and_writes_updater_script()
    {
        using var temp = new TempDir();
        var dataDir = Path.Combine(temp.Path, "data");
        var installDir = Path.Combine(temp.Path, "app");
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(installDir);
        File.WriteAllText(Path.Combine(installDir, "ForzaX.exe"), "eski");

        var source = Path.Combine(temp.Path, "payload");
        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "ForzaX.exe"), "yeni");
        File.WriteAllText(Path.Combine(source, "ForzaX.Core.dll"), "dll");
        var zipPath = Path.Combine(temp.Path, "paket.zip");
        ZipFile.CreateFromDirectory(source, zipPath);
        var zipBytes = File.ReadAllBytes(zipPath);

        var client = new FakeHttpHandler().Map(AssetUrl, zipBytes).CreateClient();
        var service = new UpdateService(client, "Lionapp1", "forzax-windows", new Version(1, 0, 0));
        var release = new ForzaX.Core.Models.ReleaseInfo
        {
            Version = new Version(2, 1, 0),
            Tag = "v2.1.0",
            AssetName = "forzaX-win-x64.zip",
            AssetUrl = AssetUrl,
            HtmlUrl = ReleaseUrl
        };

        var updater = await service.DownloadAndStageAsync(release, dataDir, installDir, "ForzaX.exe", Path.Combine(installDir, "ForzaX.exe"));

        Assert.True(File.Exists(updater));
        var staged = Path.Combine(dataDir, "updates", "staging");
        Assert.Equal("yeni", File.ReadAllText(Path.Combine(staged, "ForzaX.exe")));
        Assert.True(File.Exists(Path.Combine(staged, "ForzaX.Core.dll")));

        var script = File.ReadAllText(updater);
        Assert.Contains("robocopy", script);
        Assert.Contains("ForzaX.exe", script);
        Assert.Contains(installDir, script);
    }

    [Fact]
    public async Task Rejects_zip_with_path_traversal()
    {
        using var temp = new TempDir();
        var dataDir = Path.Combine(temp.Path, "data");
        var installDir = Path.Combine(temp.Path, "app");
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(installDir);

        var zipPath = Path.Combine(temp.Path, "kotu.zip");
        using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("../kacak.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("kötü");
        }
        var bytes = File.ReadAllBytes(zipPath);

        var client = new FakeHttpHandler().Map(AssetUrl, bytes).CreateClient();
        var service = new UpdateService(client, "Lionapp1", "forzax-windows", new Version(1, 0, 0));
        var release = new ForzaX.Core.Models.ReleaseInfo
        {
            Version = new Version(2, 0, 0),
            Tag = "v2.0.0",
            AssetName = "forzaX-win-x64.zip",
            AssetUrl = AssetUrl,
            HtmlUrl = ReleaseUrl
        };

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            service.DownloadAndStageAsync(release, dataDir, installDir, "ForzaX.exe", Path.Combine(installDir, "ForzaX.exe")));
        Assert.False(File.Exists(Path.Combine(temp.Path, "kacak.txt")));
    }

    [Fact]
    public async Task Prefers_setup_exe_asset()
    {
        const string json = """
            {"tag_name":"v3.0.0","name":"forzaX 3","body":"",
             "html_url":"https://github.com/Lionapp1/forzax-windows/releases/tag/v3.0.0",
             "published_at":"2026-12-20T10:00:00Z",
             "assets":[
               {"name":"forzaX-win-x64.zip","browser_download_url":"https://github.com/x/y/forzaX-win-x64.zip"},
               {"name":"forzaX-Setup.exe","browser_download_url":"https://github.com/x/y/forzaX-Setup.exe"}
             ]}
            """;
        var client = new FakeHttpHandler().Map(ReleaseUrl, json, mediaType: "application/json").CreateClient();
        var service = new UpdateService(client, "Lionapp1", "forzax-windows", new Version(1, 0, 0));

        var release = await service.CheckAsync();

        Assert.NotNull(release);
        Assert.Equal("forzaX-Setup.exe", release!.AssetName);
    }

    [Fact]
    public async Task Installer_asset_writes_silent_install_script()
    {
        using var temp = new TempDir();
        var dataDir = Path.Combine(temp.Path, "data");
        var installDir = Path.Combine(temp.Path, "Programs", "forzaX");
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(installDir);

        const string setupUrl = "https://github.com/Lionapp1/forzax-windows/releases/download/v3.0.0/forzaX-Setup.exe";
        var client = new FakeHttpHandler().Map(setupUrl, new byte[] { 1, 2, 3, 4 }).CreateClient();
        var service = new UpdateService(client, "Lionapp1", "forzax-windows", new Version(1, 0, 0));
        var release = new ForzaX.Core.Models.ReleaseInfo
        {
            Version = new Version(3, 0, 0),
            Tag = "v3.0.0",
            AssetName = "forzaX-Setup.exe",
            AssetUrl = setupUrl,
            HtmlUrl = ReleaseUrl
        };
        var restart = Path.Combine(installDir, "ForzaX.exe");

        var updater = await service.DownloadAndStageAsync(
            release, dataDir, installDir, "ForzaX.exe", restart);

        Assert.True(File.Exists(Path.Combine(dataDir, "updates", "forzaX-Setup.exe")));
        var script = File.ReadAllText(updater);
        Assert.Contains("/VERYSILENT", script);
        Assert.Contains("forzaX-Setup.exe", script);
        Assert.Contains(restart, script);
    }
}
