using ForzaX.Helpers;
using Microsoft.UI.Xaml;

namespace ForzaX;

public partial class App : Application
{
    public static App Instance => (App)Current;

    public static AppServices Services { get; private set; } = null!;

    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Services = AppServices.Create();
        _window = new MainWindow();
        _window.Activate();
    }
}
