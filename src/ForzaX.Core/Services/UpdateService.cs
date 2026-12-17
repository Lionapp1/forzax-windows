using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ForzaX.Core.Models;

namespace ForzaX.Core.Services;

/// <summary>
/// GitHub sürümlerinden güncelleme kontrol eder, indirir ve kurulum için
/// bir Windows komut dosyası hazırlar.
/// </summary>
public sealed class UpdateService
{
    private readonly HttpClient _http;
    private readonly string _owner;
    private readonly string _repo;
    private readonly Version _currentVersion;

    public UpdateService(HttpClient http, string owner, string repo, Version currentVersion)
    {
        _http = http;
        _owner = owner;
        _repo = repo;
        _currentVersion = currentVersion;
    }

    public string CurrentVersionText => Normalize(_currentVersion).ToString(3);

    public async Task<ReleaseInfo?> CheckAsync(CancellationToken ct = default)
    {
        var url = $"https://api.github.com/repos/{_owner}/{_repo}/releases/latest";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.UserAgent.ParseAdd("forzaX-updater");

        using var response = await _http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var tag = root.TryGetProperty("tag_name", out var tagElement) ? tagElement.GetString() ?? "" : "";
        if (!TryParseVersion(tag, out var version)) return null;
        if (Normalize(version) <= Normalize(_currentVersion)) return null;

        string? assetName = null;
        string? assetUrl = null;
        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            var candidates = new List<(string Name, string Url)>();
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                var url2 = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(url2))
                    candidates.Add((name, url2));
            }

            var best = candidates.FirstOrDefault(c =>
                c.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                c.Name.Contains("win-x64", StringComparison.OrdinalIgnoreCase));
            if (best.Name is null)
                best = candidates.FirstOrDefault(c => c.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
            if (best.Name is null) return null;

            assetName = best.Name;
            assetUrl = best.Url;
        }

        if (assetName is null || assetUrl is null) return null;

        return new ReleaseInfo
        {
            Version = version,
            Tag = tag,
            Name = root.TryGetProperty("name", out var nameElement) ? nameElement.GetString() ?? tag : tag,
            Notes = root.TryGetProperty("body", out var bodyElement) ? bodyElement.GetString() ?? "" : "",
            AssetName = assetName,
            AssetUrl = assetUrl,
            HtmlUrl = root.TryGetProperty("html_url", out var htmlElement) ? htmlElement.GetString() ?? "" : "",
            PublishedAt = root.TryGetProperty("published_at", out var published)
                           && DateTimeOffset.TryParse(published.GetString(), out var moment)
                ? moment
                : DateTimeOffset.Now
        };
    }

    /// <summary>
    /// Güncelleme paketini indirir, staging klasörüne açar ve uygulama kapandıktan
    /// sonra dosyaları değiştirip yeniden başlatan .cmd dosyasını yazar.
    /// </summary>
    public async Task<string> DownloadAndStageAsync(
        ReleaseInfo release,
        string dataDir,
        string installDir,
        string exeName,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        var updatesDir = Path.Combine(dataDir, "updates");
        var staging = Path.Combine(updatesDir, "staging");

        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);

        var zipPath = Path.Combine(updatesDir, Path.GetFileName(release.AssetName));

        using (var response = await _http.GetAsync(release.AssetUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? -1;

            await using var input = await response.Content.ReadAsStreamAsync(ct);
            await using var output = File.Create(zipPath);

            var buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, ct)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                readTotal += read;
                if (total > 0) progress?.Report(Math.Clamp((double)readTotal / total, 0, 1));
            }
        }

        try
        {
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                var root = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    var destination = Path.GetFullPath(Path.Combine(staging, entry.FullName));
                    if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Güncelleme paketi geçersiz bir yol içeriyor.");
                }
            }

            ZipFile.ExtractToDirectory(zipPath, staging, overwriteFiles: true);
        }
        finally
        {
            try { File.Delete(zipPath); } catch (IOException) { }
        }

        var updaterPath = Path.Combine(updatesDir, "forzaX-updater.cmd");
        var exePath = Path.Combine(installDir, exeName);

        var script = $"""
            @echo off
            chcp 65001 >nul
            timeout /t 4 /nobreak >nul
            robocopy "{staging}" "{installDir}" /E /IS /IT /R:5 /W:2 /NFL /NDL /NJH /NJS /NP >nul
            start "" "{exePath}"
            """;

        await File.WriteAllTextAsync(
            updaterPath,
            script.ReplaceLineEndings("\r\n"),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            ct);

        progress?.Report(1);
        return updaterPath;
    }

    public static bool TryParseVersion(string? tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;

        var cleaned = tag.Trim().TrimStart('v', 'V');
        var cut = cleaned.IndexOfAny(new[] { '-', '+', ' ' });
        if (cut >= 0) cleaned = cleaned[..cut];

        if (!Version.TryParse(cleaned, out version!)) return false;
        version = new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
        return true;
    }

    private static Version Normalize(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
