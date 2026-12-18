using ForzaX.Core.Services;

namespace ForzaX.Helpers;

/// <summary>Uygulama genelinde paylaşılan servisler.</summary>
public sealed class AppServices
{
    public HttpClient Http { get; }
    public NewsService News { get; }
    public FixtureService Fixtures { get; }
    public StandingsService Standings { get; }
    public ArticleReaderService Reader { get; }
    public SquadService Squad { get; }
    public PlayerSearchService PlayerSearch { get; }
    public EditorialService Editorial { get; }
    public SettingsService Settings { get; }
    public UpdateService Updates { get; }
    public string DataDir { get; }
    public string InstallDir { get; }

    private AppServices(
        HttpClient http,
        NewsService news,
        FixtureService fixtures,
        StandingsService standings,
        ArticleReaderService reader,
        SquadService squad,
        PlayerSearchService playerSearch,
        EditorialService editorial,
        SettingsService settings,
        UpdateService updates,
        string dataDir,
        string installDir)
    {
        Http = http;
        News = news;
        Fixtures = fixtures;
        Standings = standings;
        Reader = reader;
        Squad = squad;
        PlayerSearch = playerSearch;
        Editorial = editorial;
        Settings = settings;
        Updates = updates;
        DataDir = dataDir;
        InstallDir = installDir;
    }

    public static AppServices Create()
    {
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "forzaX");
        Directory.CreateDirectory(dataDir);

        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"forzaX/{AppInfo.VersionText} windows");

        var settings = new SettingsService(dataDir);

        return new AppServices(
            http,
            new NewsService(http, dataDir),
            new FixtureService(http, dataDir),
            new StandingsService(http, dataDir),
            new ArticleReaderService(http, dataDir),
            new SquadService(http, dataDir),
            new PlayerSearchService(http),
            new EditorialService(dataDir),
            settings,
            new UpdateService(http, AppInfo.GitHubOwner, AppInfo.GitHubRepo, AppInfo.Version),
            dataDir,
            AppContext.BaseDirectory);
    }
}
