using ForzaX.Helpers;
using Microsoft.UI.Xaml;

namespace ForzaX;

public partial class App : Application
{
    private static readonly string CrashLogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "forzaX", "logs");

    public static App Instance => (App)Current;

    public static AppServices Services { get; private set; } = null!;

    private Window? _window;

    public App()
    {
        UnhandledException += (_, args) => LogCrash(args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogCrash(args.ExceptionObject as Exception);

        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            Services = AppServices.Create();
            _window = new MainWindow();
        }
        catch (Exception ex)
        {
            LogCrash(ex);
            _window = new ErrorWindow(ex);
        }

        _window.Activate();
    }

    private static void LogCrash(Exception? exception)
    {
        if (exception is null) return;

        try
        {
            Directory.CreateDirectory(CrashLogDirectory);
            var path = Path.Combine(CrashLogDirectory, $"crash-{DateTime.Now:yyyyMMdd-HHmmss}.log");
            File.WriteAllText(path, BuildReport(exception));
        }
        catch (Exception)
        {
            // Günlük yazılamıyorsa yapılacak bir şey yok.
        }
    }

    public static string BuildReport(Exception exception) =>
        $"""
        forzaX {AppInfo.VersionText}
        {DateTimeOffset.Now:O}
        {Environment.OSVersion}

        {exception}
        """;
}
